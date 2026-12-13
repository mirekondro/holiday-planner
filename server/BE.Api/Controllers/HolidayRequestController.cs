using BE.Api.Auth;
using BE.Api.Contracts;
using BE.Domain.Holiday;
using BE.Infrastructure.Database;
using BE.Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static BE.Api.Contracts.HolidayRequestMapping;

namespace BE.Api.Controllers;

[ApiController]
[Route("api/holiday-requests")]
[Authorize(Policy = Policies.Employee)]
public class HolidayRequestsController(AppDataConnection db, TimeProvider time) : ControllerBase
{
    [HttpPost("preview")]
    [ProducesResponseType<HolidayRequestPreviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<HolidayRequestPreviewDto>> Preview(CreateHolidayRequestRequest body)
    {
        if (CurrentEmployeeId() is not { } employeeId)
            return Forbid();

        var (_, validation) = await ValidateAsync(employeeId, body);
        if (validation is null)
            return Forbid();

        return ToPreview(validation);
    }

    [HttpPost]
    [ProducesResponseType<HolidayRequestDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HolidayRequestDto>> Create(CreateHolidayRequestRequest body)
    {
        if (CurrentEmployeeId() is not { } employeeId)
            return Forbid();

        var (request, validation) = await ValidateAsync(employeeId, body);
        if (validation is null)
            return Forbid();

        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                ModelState.AddModelError("request", error.ToString());
            return ValidationProblem(ModelState);
        }

        if (await OverlapsAsync(employeeId, request.From, request.To))
            return Conflict(new ProblemDetails { Title = "You already have a holiday request in this period." });

        var entity = new RequestEntity
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            Type = nameof(RequestType.Holiday),
            Account = request.Account.ToString(),
            StartDate = request.From,
            EndDate = request.To,
            Hours = validation.Cost!.TotalHours,
            IsMainHoliday = request.IsMainHoliday,
            Status = nameof(RequestStatus.Pending),
            CreatedAt = time.GetUtcNow(),
        };
        await db.InsertAsync(entity);

        return Created($"/api/holiday-requests/{entity.Id}", ToDto(entity));
    }

    [HttpGet("mine")]
    [ProducesResponseType<List<HolidayRequestDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<HolidayRequestDto>>> Mine()
    {
        if (CurrentEmployeeId() is not { } employeeId)
            return Forbid();

        var requests = await db.Requests
            .Where(r => r.EmployeeId == employeeId)
            .OrderByDescending(r => r.StartDate)
            .ToListAsync();

        return requests.Select(ToDto).ToList();
    }

    [HttpPost("{id:guid}/withdraw")]
    [ProducesResponseType<HolidayRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HolidayRequestDto>> Withdraw(Guid id)
    {
        if (CurrentEmployeeId() is not { } employeeId)
            return Forbid();

        var request = await db.Requests.FirstOrDefaultAsync(r => r.Id == id && r.EmployeeId == employeeId);
        if (request is null)
            return NotFound();

        if (request.Status != nameof(RequestStatus.Pending))
            return Conflict(new ProblemDetails
            {
                Title = "Only pending requests can be withdrawn. Approved holiday is cancelled with a cancellation request."
            });

        request.Status = nameof(RequestStatus.Withdrawn);
        await db.UpdateAsync(request);

        return ToDto(request);
    }

    private async Task<(HolidayRequest Request, HolidayRequestValidation? Validation)> ValidateAsync(
        Guid employeeId, CreateHolidayRequestRequest body)
    {
        var request = new HolidayRequest(body.Account!.Value, body.From!.Value, body.To!.Value, Today(), body.IsMainHoliday);

        var employment = await db.LoadEmploymentAsync(employeeId);
        if (employment is null)
            return (request, null);

        var entries = await db.LoadLedgerAsync(employeeId);
        var daysOff = await db.LoadDaysOffAsync(request.From, request.To);

        var validation = HolidayRequestValidator.Validate(request, employment, entries, daysOff,
            await db.LoadAccrualRulesAsync(), await db.LoadRequestRulesAsync(request.From));

        return (request, validation);
    }

    private Task<bool> OverlapsAsync(Guid employeeId, DateOnly from, DateOnly to)
    {
        var open = new[] { nameof(RequestStatus.Pending), nameof(RequestStatus.Approved) };
        // Holiday taken back by an approved cancellation (e.g. by the employer) no longer blocks the dates.
        var cancelled = db.Requests
            .Where(c => c.Type == nameof(RequestType.Cancellation) && c.Status == nameof(RequestStatus.Approved)
                        && c.RelatedRequestId != null)
            .Select(c => c.RelatedRequestId!.Value);

        return db.Requests.AnyAsync(r =>
            r.EmployeeId == employeeId
            && r.Type == nameof(RequestType.Holiday)
            && open.Contains(r.Status)
            && !cancelled.Contains(r.Id)
            && r.StartDate <= to
            && r.EndDate >= from);
    }

    private Guid? CurrentEmployeeId() =>
        Guid.TryParse(User.FindFirst(AuthClaims.EmployeeId)?.Value, out var id) ? id : null;

    private DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    private static HolidayRequestPreviewDto ToPreview(HolidayRequestValidation v) =>
        new(v.Cost?.TotalHours ?? 0m,
            v.Cost?.Days.Select(d => new HolidayCostDayDto(d.Date, d.Hours)).ToList() ?? [],
            v.Errors.ToList());
}