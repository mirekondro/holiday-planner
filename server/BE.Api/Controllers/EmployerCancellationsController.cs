using BE.Api.Auth;
using BE.Api.Contracts;
using BE.Domain.Holiday;
using BE.Infrastructure.Database;
using BE.Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BE.Api.Controllers;

/// <summary>
/// The employer (accountant) takes back approved holiday that has not started yet (issue #39).
/// The holiday request stays as it was; a 'Cancellation' request linked to it records who, when and why,
/// and the used hours are returned to the ledger with 'CancellationReturn' entries – nothing is deleted.
/// </summary>
[ApiController]
[Route("api/employer-cancellations")]
[Authorize(Policy = Policies.Accountant)]
public class EmployerCancellationsController(AppDataConnection db, TimeProvider time) : ControllerBase
{
    private const string Holiday = nameof(RequestType.Holiday);
    private const string Cancellation = nameof(RequestType.Cancellation);
    private const string Approved = nameof(RequestStatus.Approved);

    /// <summary>An employee's approved holiday that has not started and is not cancelled – what can still be cancelled.</summary>
    [HttpGet("cancellable")]
    public async Task<List<CancellableHolidayDto>> Cancellable([FromQuery] Guid employeeId)
    {
        var today = Today();
        var cancelled = CancelledHolidayIds();

        var holidays = await db.Requests
            .Where(r => r.EmployeeId == employeeId && r.Type == Holiday && r.Status == Approved
                        && r.StartDate != null && r.StartDate > today && !cancelled.Contains(r.Id))
            .OrderBy(r => r.StartDate)
            .ToListAsync();

        return holidays
            .Select(r => new CancellableHolidayDto(r.Id, Enum.Parse<HolidayAccount>(r.Account), r.StartDate!.Value,
                r.EndDate!.Value, r.Hours, r.IsMainHoliday))
            .ToList();
    }

    /// <summary>The employee's holiday that the employer has cancelled, newest first.</summary>
    [HttpGet]
    public async Task<List<EmployerCancellationDto>> List([FromQuery] Guid employeeId)
    {
        var cancellations = await db.Requests
            .Where(r => r.EmployeeId == employeeId && r.Type == Cancellation && r.InitiatedByEmployer)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return cancellations.Select(ToDto).ToList();
    }

    [HttpPost]
    [ProducesResponseType<EmployerCancellationDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployerCancellationDto>> Create(EmployerCancellationRequest request)
    {
        var holidayId = request.HolidayRequestId!.Value; // [Required] already rejected null with 400
        var holiday = await db.Requests.FirstOrDefaultAsync(r => r.Id == holidayId);
        if (holiday is null || holiday.StartDate is null || holiday.EndDate is null)
            return NotFound();

        var account = Enum.Parse<HolidayAccount>(holiday.Account);
        var alreadyCancelled = await db.Requests.AnyAsync(r =>
            r.Type == Cancellation && r.Status == Approved && r.RelatedRequestId == holidayId);
        var today = Today();

        var errors = EmployerCancellationRules.Validate(
            holiday.Type == Holiday && holiday.Status == Approved, alreadyCancelled, account,
            holiday.StartDate.Value, today, request.Reason, request.ForceMajeure);

        if (errors.Contains(EmployerCancellationError.AlreadyCancelled))
            return Conflict(new ProblemDetails { Title = "This holiday has already been cancelled." });
        foreach (var error in errors)
            ModelState.AddModelError(FieldFor(error), MessageFor(error));
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        // Give back exactly what the approval took, earning year by earning year.
        var usage = await db.LedgerEntries
            .Where(e => e.RequestId == holidayId && e.Type == nameof(LedgerEntryType.Usage))
            .ToListAsync();

        var now = time.GetUtcNow();
        var cancellation = new RequestEntity
        {
            Id = Guid.NewGuid(),
            EmployeeId = holiday.EmployeeId,
            Type = Cancellation,
            Account = holiday.Account,
            StartDate = holiday.StartDate,
            EndDate = holiday.EndDate,
            Hours = -usage.Sum(e => e.Hours),
            IsMainHoliday = holiday.IsMainHoliday,
            RelatedRequestId = holidayId,
            Status = Approved,
            CreatedAt = now,
            DecidedBy = CurrentUserId(),
            DecidedAt = now,
            Comment = request.Reason.Trim(),
            InitiatedByEmployer = true,
            LossNote = string.IsNullOrWhiteSpace(request.LossNote) ? null : request.LossNote.Trim(),
        };

        await using (var tx = await db.BeginTransactionAsync())
        {
            await db.InsertAsync(cancellation);
            foreach (var used in usage)
            {
                await db.InsertAsync(new LedgerEntryEntity
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = used.EmployeeId,
                    Account = used.Account,
                    EarningYear = used.EarningYear,
                    EntryDate = today,
                    Type = nameof(LedgerEntryType.CancellationReturn),
                    Hours = -used.Hours, // usage is negative, the return is positive
                    RequestId = cancellation.Id,
                    Note = "Holiday cancelled by the employer",
                    CreatedAt = now,
                });
            }
            await tx.CommitAsync();
        }

        return Created($"/api/employer-cancellations?employeeId={holiday.EmployeeId}", ToDto(cancellation));
    }

    private IQueryable<Guid> CancelledHolidayIds() =>
        db.Requests
            .Where(c => c.Type == Cancellation && c.Status == Approved && c.RelatedRequestId != null)
            .Select(c => c.RelatedRequestId!.Value);

    private static string FieldFor(EmployerCancellationError error) => error switch
    {
        EmployerCancellationError.ReasonRequired => nameof(EmployerCancellationRequest.Reason),
        EmployerCancellationError.Week6NeedsForceMajeure => nameof(EmployerCancellationRequest.ForceMajeure),
        _ => nameof(EmployerCancellationRequest.HolidayRequestId),
    };

    private static string MessageFor(EmployerCancellationError error) => error switch
    {
        EmployerCancellationError.NotAnApprovedHoliday => "Only approved holiday can be cancelled by the employer.",
        EmployerCancellationError.AlreadyStarted => "The holiday has already started and can never be interrupted.",
        EmployerCancellationError.ReasonRequired => $"Give a reason (at least {EmployerCancellationRules.MinReasonLength} characters).",
        EmployerCancellationError.Week6NeedsForceMajeure =>
            "A planned 6th-week holiday may only be cancelled in a force-majeure-like situation. Confirm that this is one.",
        _ => error.ToString(),
    };

    private static EmployerCancellationDto ToDto(RequestEntity c) => new(
        c.Id, c.RelatedRequestId!.Value, c.EmployeeId, Enum.Parse<HolidayAccount>(c.Account),
        c.StartDate!.Value, c.EndDate!.Value, c.Hours, c.Comment ?? "", c.LossNote, c.CreatedAt);

    private Guid? CurrentUserId() =>
        Guid.TryParse(User.FindFirst(AuthClaims.UserId)?.Value, out var id) ? id : null;

    private DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);
}
