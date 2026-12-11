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
/// Illness before or during approved holiday – a "holiday obstacle" (issue #38). Accounting registers the sick period;
/// the replaced holiday days go back to the balance with 'ObstacleReturn' ledger entries. The holiday request itself
/// stays as it was approved. The rules (waiting days, documentation, 6th week) live in <see cref="HolidayObstacleRules"/>.
/// </summary>
[ApiController]
[Route("api/holiday-obstacles")]
[Authorize(Policy = Policies.Accountant)]
public class HolidayObstaclesController(AppDataConnection db, TimeProvider time) : ControllerBase
{
    private const string Holiday = nameof(RequestType.Holiday);
    private const string Cancellation = nameof(RequestType.Cancellation);
    private const string Approved = nameof(RequestStatus.Approved);
    private const string Usage = nameof(LedgerEntryType.Usage);
    private const string ObstacleReturn = nameof(LedgerEntryType.ObstacleReturn);

    /// <summary>How far back illness can still be registered (documentation often arrives after the holiday).</summary>
    private const int DaysBack = 180;

    /// <summary>The employee's approved holiday that has started (or ended in the last 180 days) and is not cancelled.</summary>
    [HttpGet("eligible")]
    public async Task<List<ObstacleHolidayDto>> Eligible([FromQuery] Guid employeeId)
    {
        var today = Today();
        var since = today.AddDays(-DaysBack);
        var cancelled = CancelledHolidayIds();

        var holidays = await db.Requests
            .Where(r => r.EmployeeId == employeeId && r.Type == Holiday && r.Status == Approved
                        && r.StartDate != null && r.StartDate <= today && r.EndDate >= since
                        && !cancelled.Contains(r.Id))
            .OrderByDescending(r => r.StartDate)
            .ToListAsync();

        return holidays
            .Select(r => new ObstacleHolidayDto(r.Id, Enum.Parse<HolidayAccount>(r.Account), r.StartDate!.Value,
                r.EndDate!.Value, r.Hours, r.IsMainHoliday))
            .ToList();
    }

    /// <summary>Registered illness for the employee, newest first.</summary>
    [HttpGet]
    public async Task<List<HolidayObstacleDto>> List([FromQuery] Guid employeeId)
    {
        var obstacles = await db.HolidayObstacles
            .Where(o => o.EmployeeId == employeeId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var obstacleIds = obstacles.Select(o => o.Id).ToList();
        var holidayIds = obstacles.Select(o => o.HolidayRequestId).Distinct().ToList();
        var days = (await db.HolidayObstacleDays.Where(d => obstacleIds.Contains(d.ObstacleId)).ToListAsync())
            .ToLookup(d => d.ObstacleId);
        var holidays = (await db.Requests.Where(r => holidayIds.Contains(r.Id)).ToListAsync())
            .ToDictionary(r => r.Id);

        return obstacles.Select(o => ToDto(o, holidays[o.HolidayRequestId], days[o.Id])).ToList();
    }

    [HttpPost]
    [ProducesResponseType<HolidayObstacleDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HolidayObstacleDto>> Create(HolidayObstacleRequest request)
    {
        // [Required] already rejected nulls with 400.
        var holidayId = request.HolidayRequestId!.Value;
        var sick = new SickPeriod(request.SickFrom!.Value, request.SickTo!.Value);

        var holiday = await db.Requests.FirstOrDefaultAsync(r => r.Id == holidayId);
        if (holiday is null || holiday.StartDate is null || holiday.EndDate is null)
            return NotFound();

        var employment = await db.LoadEmploymentAsync(holiday.EmployeeId);
        if (employment is null)
            return NotFound();

        var account = Enum.Parse<HolidayAccount>(holiday.Account);
        var holidayStart = holiday.StartDate.Value;
        var holidayEnd = holiday.EndDate.Value;
        var today = Today();

        var isCancelled = await db.Requests.AnyAsync(r =>
            r.Type == Cancellation && r.Status == Approved && r.RelatedRequestId == holidayId);
        var registered = (await db.HolidayObstacles.Where(o => o.HolidayRequestId == holidayId).ToListAsync())
            .Select(o => new SickPeriod(o.SickFrom, o.SickTo))
            .ToList();

        var errors = HolidayObstacleRules.Validate(
            new HolidayObstacleCase(holiday.Type == Holiday && holiday.Status == Approved, isCancelled, account,
                holidayStart, holidayEnd, sick, request.DocumentationReceived, request.Week6SpecialCase),
            registered, today);

        foreach (var error in errors)
            ModelState.AddModelError(FieldFor(error), MessageFor(error));
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        // Only the part of the sick period that falls inside the holiday matters.
        var from = sick.From > holidayStart ? sick.From : holidayStart;
        var to = sick.To < holidayEnd ? sick.To : holidayEnd;
        var cost = HolidayCostCalculator.Calculate(employment, from, to, await db.LoadDaysOffAsync(from, to));

        var kind = HolidayObstacleRules.KindOf(holidayStart, sick.From);
        var days = HolidayObstacleRules.Calculate(kind, account, cost.Days, await WaitingDaysUsedAsync(holiday.EmployeeId));
        if (days.Count == 0)
        {
            ModelState.AddModelError(nameof(HolidayObstacleRequest.SickFrom),
                "The sick period has no holiday working days (only weekends or days off).");
            return ValidationProblem(ModelState);
        }

        // Give back what the holiday used and has not been given back yet, earning year by earning year.
        var ledger = await db.LedgerEntries
            .Where(e => e.RequestId == holidayId && (e.Type == Usage || e.Type == ObstacleReturn))
            .ToListAsync();
        var stillUsed = ledger
            .GroupBy(e => e.EarningYear)
            .Select(g => new HolidayAllocation(g.Key, -g.Sum(e => e.Hours))) // usage is negative, returns positive
            .ToList();
        var allocations = HolidayObstacleRules.SplitReturn(days.Where(d => d.Replaced).Sum(d => d.Hours), stillUsed);

        var now = time.GetUtcNow();
        var obstacle = new HolidayObstacleEntity
        {
            Id = Guid.NewGuid(),
            EmployeeId = holiday.EmployeeId,
            HolidayRequestId = holidayId,
            Kind = kind.ToString(),
            SickFrom = sick.From,
            SickTo = sick.To,
            DocumentationReceived = request.DocumentationReceived,
            Week6SpecialCase = request.Week6SpecialCase,
            ReturnedHours = allocations.Sum(a => a.Hours),
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            RegisteredBy = CurrentUserId(),
            CreatedAt = now,
        };
        var dayRows = days
            .Select(d => new HolidayObstacleDayEntity { ObstacleId = obstacle.Id, Day = d.Date, Hours = d.Hours, Replaced = d.Replaced })
            .ToList();

        await using (var tx = await db.BeginTransactionAsync())
        {
            await db.InsertAsync(obstacle);
            foreach (var row in dayRows)
                await db.InsertAsync(row);
            foreach (var allocation in allocations)
            {
                await db.InsertAsync(new LedgerEntryEntity
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = holiday.EmployeeId,
                    Account = holiday.Account,
                    EarningYear = allocation.EarningYear,
                    EntryDate = today,
                    Type = ObstacleReturn,
                    Hours = allocation.Hours,
                    RequestId = holidayId,
                    ObstacleId = obstacle.Id,
                    Note = kind == HolidayObstacleKind.IllBeforeStart ? "Ill before the holiday started" : "Ill during the holiday",
                    CreatedAt = now,
                });
            }
            await tx.CommitAsync();
        }

        return Created($"/api/holiday-obstacles?employeeId={holiday.EmployeeId}", ToDto(obstacle, holiday, dayRows));
    }

    /// <summary>Waiting days the employee has already had, per holiday year (1 Sep – 31 Aug).</summary>
    private async Task<Dictionary<int, int>> WaitingDaysUsedAsync(Guid employeeId)
    {
        var waitingDays = await (
                from d in db.HolidayObstacleDays
                join o in db.HolidayObstacles on d.ObstacleId equals o.Id
                where o.EmployeeId == employeeId && !d.Replaced
                select d.Day)
            .ToListAsync();

        return waitingDays
            .GroupBy(HolidayObstacleRules.HolidayYearOf)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    private IQueryable<Guid> CancelledHolidayIds() =>
        db.Requests
            .Where(c => c.Type == Cancellation && c.Status == Approved && c.RelatedRequestId != null)
            .Select(c => c.RelatedRequestId!.Value);

    private static string FieldFor(HolidayObstacleError error) => error switch
    {
        HolidayObstacleError.SickPeriodInvalid => nameof(HolidayObstacleRequest.SickTo),
        HolidayObstacleError.SickInFuture or HolidayObstacleError.OutsideHoliday
            or HolidayObstacleError.OverlapsRegisteredIllness => nameof(HolidayObstacleRequest.SickFrom),
        HolidayObstacleError.DocumentationRequired => nameof(HolidayObstacleRequest.DocumentationReceived),
        HolidayObstacleError.Week6NeedsSpecialCase => nameof(HolidayObstacleRequest.Week6SpecialCase),
        _ => nameof(HolidayObstacleRequest.HolidayRequestId),
    };

    private static string MessageFor(HolidayObstacleError error) => error switch
    {
        HolidayObstacleError.NotAnApprovedHoliday => "Illness can only be registered for approved holiday.",
        HolidayObstacleError.HolidayCancelled => "This holiday was cancelled – its hours are already back.",
        HolidayObstacleError.HolidayNotStarted =>
            "The holiday has not started yet. Register the illness from the first holiday day.",
        HolidayObstacleError.SickPeriodInvalid => "The last sick day must be on or after the first one.",
        HolidayObstacleError.SickInFuture => "The illness cannot start in the future.",
        HolidayObstacleError.OutsideHoliday => "The sick period must overlap the holiday.",
        HolidayObstacleError.DocumentationRequired =>
            "Illness during the holiday needs medical documentation before replacement holiday is given.",
        HolidayObstacleError.Week6NeedsSpecialCase =>
            "The 6th week is only suspended in special cases. Confirm that this is one.",
        HolidayObstacleError.OverlapsRegisteredIllness => "Part of this period is already registered as illness.",
        _ => error.ToString(),
    };

    private static HolidayObstacleDto ToDto(HolidayObstacleEntity o, RequestEntity holiday,
        IEnumerable<HolidayObstacleDayEntity> days)
    {
        var dayDtos = days.OrderBy(d => d.Day).Select(d => new HolidayObstacleDayDto(d.Day, d.Hours, d.Replaced)).ToList();
        return new HolidayObstacleDto(o.Id, o.HolidayRequestId, o.EmployeeId, Enum.Parse<HolidayAccount>(holiday.Account),
            holiday.StartDate!.Value, holiday.EndDate!.Value, Enum.Parse<HolidayObstacleKind>(o.Kind), o.SickFrom, o.SickTo,
            o.DocumentationReceived, dayDtos.Count(d => !d.Replaced), o.ReturnedHours, o.Note, dayDtos, o.CreatedAt);
    }

    private Guid? CurrentUserId() =>
        Guid.TryParse(User.FindFirst(AuthClaims.UserId)?.Value, out var id) ? id : null;

    private DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);
}
