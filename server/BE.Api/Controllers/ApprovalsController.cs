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

[ApiController]
[Route("api/approvals")]
[Authorize(Policy = Policies.Accountant)]
public class ApprovalsController(AppDataConnection db, TimeProvider time) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<RequestForApprovalDto>>(StatusCodes.Status200OK)]
    public async Task<List<RequestForApprovalDto>> Pending()
    {
        var pending = await db.Requests
            .Where(r => r.Status == nameof(RequestStatus.Pending))
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();

        var employeeIds = pending.Select(r => r.EmployeeId).Distinct().ToList();
        var names = (await db.Employees.Where(e => employeeIds.Contains(e.Id)).ToListAsync())
            .ToDictionary(e => e.Id, e => $"{e.FirstName} {e.LastName}");

        var result = new List<RequestForApprovalDto>();
        foreach (var request in pending)
        {
            var available = await AvailableHoursAsync(request);
            result.Add(new RequestForApprovalDto(HolidayRequestMapping.ToDto(request),
                                                 names.GetValueOrDefault(request.EmployeeId, ""), available));
        }

        return result;
    }

    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType<HolidayRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HolidayRequestDto>> Approve(Guid id, DecideRequestBody body)
    {
        var request = await db.Requests.FirstOrDefaultAsync(r => r.Id == id);
        if (request is null)
            return NotFound();

        if (request.Status != nameof(RequestStatus.Pending))
            return Conflict(new ProblemDetails { Title = "Only pending requests can be approved or declined." });

        if (request.Type == nameof(RequestType.Cancellation))
            return await ApproveCancellationAsync(request, body);

        if (request.Type == nameof(RequestType.Transfer))
            return await ApproveTransferAsync(request, body);

        if (request.Type != nameof(RequestType.Holiday))
            return Conflict(new ProblemDetails { Title = $"{request.Type} requests cannot be approved here yet." });

        var employment = await db.LoadEmploymentAsync(request.EmployeeId);
        if (employment is null)
            return NotFound();

        var account = Enum.Parse<HolidayAccount>(request.Account);
        var from = request.StartDate!.Value;
        var to = request.EndDate!.Value;
        var entries = await db.LoadLedgerAsync(request.EmployeeId);
        var daysOff = await db.LoadDaysOffAsync(from, to);
        var requestedOn = DateOnly.FromDateTime(request.CreatedAt.LocalDateTime);

        var accrualRules = await db.LoadAccrualRulesAsync();
        var holiday = new HolidayRequest(account, from, to, requestedOn, request.IsMainHoliday);
        var validation = HolidayRequestValidator.Validate(holiday, employment, entries, daysOff,
            accrualRules, await db.LoadRequestRulesAsync(from));

        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                ModelState.AddModelError("request", error.ToString());
            return ValidationProblem(ModelState);
        }

        var hours = validation.Cost!.TotalHours;
        var allocations = HolidayConsumption.Allocate(employment, account, from, hours, entries, accrualRules);
        var now = time.GetUtcNow();
        var comment = CleanComment(body.Comment);
        var decidedBy = CurrentUserId();

        await using (var tx = await db.BeginTransactionAsync())
        {
            var updated = await db.Requests
                .Where(r => r.Id == id && r.Status == nameof(RequestStatus.Pending))
                .Set(r => r.Status, nameof(RequestStatus.Approved))
                .Set(r => r.Hours, hours)
                .Set(r => r.DecidedBy, decidedBy)
                .Set(r => r.DecidedAt, (DateTimeOffset?)now)
                .Set(r => r.Comment, comment)
                .UpdateAsync();

            if (updated == 0)
                return Conflict(new ProblemDetails { Title = "The request was decided by someone else in the meantime." });

            foreach (var allocation in allocations)
            {
                await db.InsertAsync(new LedgerEntryEntity
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = request.EmployeeId,
                    Account = request.Account,
                    EarningYear = allocation.EarningYear,
                    EntryDate = from,
                    Type = nameof(LedgerEntryType.Usage),
                    Hours = -allocation.Hours,
                    RequestId = request.Id,
                    CreatedAt = now,
                });
            }

            await tx.CommitAsync();
        }

        request.Status = nameof(RequestStatus.Approved);
        request.Hours = hours;
        request.DecidedBy = decidedBy;
        request.DecidedAt = now;
        request.Comment = comment;

        return HolidayRequestMapping.ToDto(request);
    }

    [HttpPost("{id:guid}/decline")]
    [ProducesResponseType<HolidayRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HolidayRequestDto>> Decline(Guid id, DecideRequestBody body)
    {
        var now = time.GetUtcNow();
        var comment = CleanComment(body.Comment);
        var decidedBy = CurrentUserId();

        var updated = await db.Requests
            .Where(r => r.Id == id && r.Status == nameof(RequestStatus.Pending))
            .Set(r => r.Status, nameof(RequestStatus.Declined))
            .Set(r => r.DecidedBy, decidedBy)
            .Set(r => r.DecidedAt, (DateTimeOffset?)now)
            .Set(r => r.Comment, comment)
            .UpdateAsync();

        var request = await db.Requests.FirstOrDefaultAsync(r => r.Id == id);
        if (request is null)
            return NotFound();

        if (updated == 0)
            return Conflict(new ProblemDetails { Title = "Only pending requests can be approved or declined." });

        return HolidayRequestMapping.ToDto(request);
    }

    private async Task<ActionResult<HolidayRequestDto>> ApproveCancellationAsync(RequestEntity cancellation,
        DecideRequestBody body)
    {
        var holidayId = cancellation.RelatedRequestId!.Value;
        var holiday = await db.Requests.FirstOrDefaultAsync(r => r.Id == holidayId);
        if (holiday is null || holiday.StartDate is null)
            return NotFound();

        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var alreadyCancelled = await db.Requests.AnyAsync(r =>
            r.Type == nameof(RequestType.Cancellation) && r.Status == nameof(RequestStatus.Approved)
            && r.RelatedRequestId == holidayId);

        var errors = CancellationRequestRules.Validate(
            holiday.Type == nameof(RequestType.Holiday) && holiday.Status == nameof(RequestStatus.Approved),
            alreadyCancelled, false, holiday.StartDate.Value, today);

        if (errors.Count > 0)
        {
            foreach (var error in errors)
                ModelState.AddModelError("request", error.ToString());
            return ValidationProblem(ModelState);
        }

        var usage = await db.LedgerEntries
            .Where(e => e.RequestId == holidayId && e.Type == nameof(LedgerEntryType.Usage))
            .ToListAsync();
        var returned = -usage.Sum(e => e.Hours);
        var now = time.GetUtcNow();
        var comment = CleanComment(body.Comment);
        var decidedBy = CurrentUserId();

        await using (var tx = await db.BeginTransactionAsync())
        {
            var updated = await db.Requests
                .Where(r => r.Id == cancellation.Id && r.Status == nameof(RequestStatus.Pending))
                .Set(r => r.Status, nameof(RequestStatus.Approved))
                .Set(r => r.Hours, returned)
                .Set(r => r.DecidedBy, decidedBy)
                .Set(r => r.DecidedAt, (DateTimeOffset?)now)
                .Set(r => r.Comment, comment)
                .UpdateAsync();

            if (updated == 0)
                return Conflict(new ProblemDetails { Title = "The request was decided by someone else in the meantime." });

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
                    Hours = -used.Hours,
                    RequestId = cancellation.Id,
                    Note = "Holiday cancelled at the employee's request",
                    CreatedAt = now,
                });
            }

            await tx.CommitAsync();
        }

        cancellation.Status = nameof(RequestStatus.Approved);
        cancellation.Hours = returned;
        cancellation.DecidedBy = decidedBy;
        cancellation.DecidedAt = now;
        cancellation.Comment = comment;

        return HolidayRequestMapping.ToDto(cancellation);
    }

    private async Task<ActionResult<HolidayRequestDto>> ApproveTransferAsync(RequestEntity transfer, DecideRequestBody body)
    {
        var employment = await db.LoadEmploymentAsync(transfer.EmployeeId);
        if (employment is null || transfer.EarningYear is not { } sourceYear)
            return NotFound();

        var account = Enum.Parse<HolidayAccount>(transfer.Account);
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var entries = await db.LoadLedgerAsync(transfer.EmployeeId);
        var sourceBalance = HolidayBalance.InEarningYear(employment, account, sourceYear, today, entries,
            await db.LoadAccrualRulesAsync());
        var alreadyTransferred = await db.Requests
            .Where(r => r.EmployeeId == transfer.EmployeeId && r.Type == nameof(RequestType.Transfer)
                        && r.Account == transfer.Account && r.EarningYear == sourceYear
                        && r.Status == nameof(RequestStatus.Approved))
            .SumAsync(r => (decimal?)r.Hours) ?? 0m;

        var errors = TransferRules.Validate(transfer.Hours, employment.ScheduleOn(today)?.WeeklyHours ?? 0m,
            alreadyTransferred, sourceBalance);
        if (errors.Count > 0)
        {
            foreach (var error in errors)
                ModelState.AddModelError("request", error.ToString());
            return ValidationProblem(ModelState);
        }

        var now = time.GetUtcNow();
        var comment = CleanComment(body.Comment);
        var decidedBy = CurrentUserId();

        await using (var tx = await db.BeginTransactionAsync())
        {
            var updated = await db.Requests
                .Where(r => r.Id == transfer.Id && r.Status == nameof(RequestStatus.Pending))
                .Set(r => r.Status, nameof(RequestStatus.Approved))
                .Set(r => r.DecidedBy, decidedBy)
                .Set(r => r.DecidedAt, (DateTimeOffset?)now)
                .Set(r => r.Comment, comment)
                .UpdateAsync();

            if (updated == 0)
                return Conflict(new ProblemDetails { Title = "The request was decided by someone else in the meantime." });

            await db.InsertAsync(TransferEntry(transfer, sourceYear, LedgerEntryType.TransferOut, -transfer.Hours, today, now));
            await db.InsertAsync(TransferEntry(transfer, sourceYear + 1, LedgerEntryType.TransferIn, transfer.Hours, today, now));

            await tx.CommitAsync();
        }

        transfer.Status = nameof(RequestStatus.Approved);
        transfer.DecidedBy = decidedBy;
        transfer.DecidedAt = now;
        transfer.Comment = comment;

        return HolidayRequestMapping.ToDto(transfer);
    }

    private static LedgerEntryEntity TransferEntry(RequestEntity transfer, int earningYear, LedgerEntryType type,
        decimal hours, DateOnly date, DateTimeOffset now) =>
        new()
        {
            Id = Guid.NewGuid(),
            EmployeeId = transfer.EmployeeId,
            Account = transfer.Account,
            EarningYear = earningYear,
            EntryDate = date,
            Type = type.ToString(),
            Hours = hours,
            RequestId = transfer.Id,
            Note = "Transferred to the next holiday year",
            CreatedAt = now,
        };

    private async Task<decimal> AvailableHoursAsync(RequestEntity request)
    {
        var employment = await db.LoadEmploymentAsync(request.EmployeeId);
        if (employment is null)
            return 0m;

        var entries = await db.LoadLedgerAsync(request.EmployeeId);
        var date = request.StartDate ?? DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var available = HolidayBalance.Available(employment, Enum.Parse<HolidayAccount>(request.Account), date,
                                                 entries, await db.LoadAccrualRulesAsync());

        return Math.Round(available, 2);
    }

    private Guid? CurrentUserId() =>
        Guid.TryParse(User.FindFirst(AuthClaims.UserId)?.Value, out var id) ? id : null;

    private static string? CleanComment(string? comment) =>
        string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
}