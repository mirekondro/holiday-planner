using BE.Api.Contracts;
using BE.Domain.Holiday;
using BE.Infrastructure.Database;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BE.Api.Controllers;

/// <summary>
/// The shared holiday calendar. Any logged-in user may read it (the assignment: everyone can see everyone's
/// planned holiday), so it returns only who is away when – nothing else about the request.
/// </summary>
[ApiController]
[Route("api/calendar")]
public class CalendarController(AppDataConnection db) : ControllerBase
{
    private const int MaxDays = 400;

    /// <summary>Approved and pending holiday overlapping [from, to]. Declined, withdrawn and cancelled holiday is left out.</summary>
    [HttpGet("absences")]
    [ProducesResponseType<List<CalendarAbsenceDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<CalendarAbsenceDto>>> GetAbsences([FromQuery, BindRequired] DateOnly from, [FromQuery, BindRequired] DateOnly to)
    {
        if (to < from)
            ModelState.AddModelError(nameof(to), "'to' must be on or after 'from'.");
        else if (to.DayNumber - from.DayNumber > MaxDays)
            ModelState.AddModelError(nameof(to), $"Ask for at most {MaxDays} days at a time.");
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var holiday = nameof(RequestType.Holiday);
        var cancellation = nameof(RequestType.Cancellation);
        var approved = nameof(RequestStatus.Approved);
        var pending = nameof(RequestStatus.Pending);

        // Holidays that an approved cancellation request has taken back.
        var cancelledIds = db.Requests
            .Where(c => c.Type == cancellation && c.Status == approved && c.RelatedRequestId != null)
            .Select(c => c.RelatedRequestId!.Value);

        var rows = await db.Requests
            .Where(r => r.Type == holiday
                        && (r.Status == approved || r.Status == pending)
                        && r.StartDate != null && r.EndDate != null
                        && r.StartDate <= to && r.EndDate >= from
                        && !cancelledIds.Contains(r.Id))
            .OrderBy(r => r.StartDate)
            .ToListAsync();

        return rows.Select(r => new CalendarAbsenceDto(
                r.Id,
                r.EmployeeId,
                r.StartDate!.Value,
                r.EndDate!.Value,
                Enum.Parse<HolidayAccount>(r.Account),
                Enum.Parse<RequestStatus>(r.Status)))
            .ToList();
    }
}
