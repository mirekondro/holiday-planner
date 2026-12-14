using System.ComponentModel.DataAnnotations;
using BE.Api.Auth;
using BE.Api.Contracts;
using BE.Domain.Holiday;
using BE.Infrastructure.Database;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BE.Api.Controllers;

[ApiController]
[Route("api/balances")]
public class BalancesController(AppDataConnection db, TimeProvider time) : ControllerBase
{
    private static readonly HolidayAccount[] Accounts = [HolidayAccount.Weeks1to5, HolidayAccount.Week6];

    [HttpGet("me")]
    [Authorize(Policy = Policies.Employee)]
    [ProducesResponseType<EmployeeBalanceDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<EmployeeBalanceDto>> Mine([FromQuery] DateOnly? on)
    {
        if (CurrentEmployeeId() is not { } employeeId)
            return Forbid();

        var balance = await BalanceAsync(employeeId, on);
        if (balance is null)
            return Forbid();

        return balance;
    }

    [HttpGet("me/projection")]
    [Authorize(Policy = Policies.Employee)]
    [ProducesResponseType<List<BalancePointDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<BalancePointDto>>> MyProjection([FromQuery, Range(1, 24)] int months = 12)
    {
        if (CurrentEmployeeId() is not { } employeeId)
            return Forbid();

        var projection = await ProjectionAsync(employeeId, months);
        if (projection is null)
            return Forbid();

        return projection;
    }

    /// <summary>
    /// Accounting overview: every employee employed on the date, their balance per account, pending requests
    /// and what needs attention (holiday that must be taken or is paid out soon, debt).
    /// </summary>
    [HttpGet("overview")]
    [Authorize(Policy = Policies.ViewAllBalances)]
    [ProducesResponseType<BalanceOverviewDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BalanceOverviewDto>> Overview([FromQuery] DateOnly? on)
    {
        var date = on ?? Today();
        var employees = await db.Employees
            .Where(e => e.EmploymentStart <= date && (e.EmploymentEnd == null || e.EmploymentEnd >= date))
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .ToListAsync();
        var pendingCounts = (await db.Requests
                .Where(r => r.Status == nameof(RequestStatus.Pending))
                .Select(r => r.EmployeeId)
                .ToListAsync())
            .CountBy(id => id)
            .ToDictionary(p => p.Key, p => p.Value);

        var accrualRules = await db.LoadAccrualRulesAsync();
        var rows = new List<BalanceOverviewRowDto>();
        foreach (var employee in employees)
        {
            // One employee at a time with the same calculation as the single-employee endpoint.
            var employment = await db.LoadEmploymentAsync(employee.Id);
            if (employment is null) continue;
            var entries = await db.LoadLedgerAsync(employee.Id);
            var pending = await db.Requests
                .Where(r => r.EmployeeId == employee.Id
                            && r.Status == nameof(RequestStatus.Pending)
                            && r.Type == nameof(RequestType.Holiday))
                .SumAsync(r => (decimal?)r.Hours) ?? 0m;

            var weeks1to5 = HolidayBalanceReport.For(employment, HolidayAccount.Weeks1to5, date, entries, accrualRules);
            var week6 = HolidayBalanceReport.For(employment, HolidayAccount.Week6, date, entries, accrualRules);
            var weeklyHours = employment.ScheduleOn(date)?.WeeklyHours ?? 0m;
            decimal? Days(decimal hours) => weeklyHours > 0 ? Math.Round(hours / (weeklyHours / 5m), 2) : null;

            var warnings = BalanceWarnings.For(weeks1to5, date)
                .Concat(BalanceWarnings.For(week6, date))
                .OrderBy(w => w.On)
                .Select(w => new BalanceWarningDto(w.Kind, w.Account, w.On, Math.Round(w.Hours, 2)))
                .ToList();

            rows.Add(new BalanceOverviewRowDto(
                employee.Id,
                $"{employee.FirstName} {employee.LastName}",
                employee.Email,
                weeklyHours,
                Math.Round(weeks1to5.Available, 2),
                Days(weeks1to5.Available),
                Math.Round(week6.Available, 2),
                Days(week6.Available),
                Math.Round(pending, 2),
                pendingCounts.GetValueOrDefault(employee.Id),
                warnings));
        }

        return new BalanceOverviewDto(
            date,
            rows,
            rows.Sum(r => r.Weeks1to5Hours),
            rows.Sum(r => r.Week6Hours),
            rows.Sum(r => r.PendingRequests));
    }

    [HttpGet("{employeeId:guid}")]
    [Authorize(Policy = Policies.ViewAllBalances)]
    [ProducesResponseType<EmployeeBalanceDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeBalanceDto>> ForEmployee(Guid employeeId, [FromQuery] DateOnly? on)
    {
        var balance = await BalanceAsync(employeeId, on);
        if (balance is null)
            return NotFound();

        return balance;
    }

    [HttpGet("{employeeId:guid}/projection")]
    [Authorize(Policy = Policies.ViewAllBalances)]
    [ProducesResponseType<List<BalancePointDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<BalancePointDto>>> ProjectionForEmployee(Guid employeeId,
        [FromQuery, Range(1, 24)] int months = 12)
    {
        var projection = await ProjectionAsync(employeeId, months);
        if (projection is null)
            return NotFound();

        return projection;
    }

    private async Task<EmployeeBalanceDto?> BalanceAsync(Guid employeeId, DateOnly? on)
    {
        var employment = await db.LoadEmploymentAsync(employeeId);
        if (employment is null)
            return null;

        var date = on ?? Today();
        var entries = await db.LoadLedgerAsync(employeeId);
        var accrualRules = await db.LoadAccrualRulesAsync();
        var pending = await db.Requests
            .Where(r => r.EmployeeId == employeeId
                        && r.Status == nameof(RequestStatus.Pending)
                        && r.Type == nameof(RequestType.Holiday))
            .ToListAsync();

        var accounts = Accounts
            .Select(account => BalanceMapping.ToDto(
                HolidayBalanceReport.For(employment, account, date, entries, accrualRules),
                pending.Where(r => r.Account == account.ToString()).Sum(r => r.Hours)))
            .ToList();

        return new EmployeeBalanceDto(employeeId, date, employment.ScheduleOn(date)?.WeeklyHours ?? 0m, accounts);
    }

    private async Task<List<BalancePointDto>?> ProjectionAsync(Guid employeeId, int months)
    {
        var employment = await db.LoadEmploymentAsync(employeeId);
        if (employment is null)
            return null;

        var entries = await db.LoadLedgerAsync(employeeId);

        return HolidayBalanceReport.Projection(employment, Today(), months, entries, await db.LoadAccrualRulesAsync())
            .Select(BalanceMapping.ToDto)
            .ToList();
    }

    private Guid? CurrentEmployeeId() =>
        Guid.TryParse(User.FindFirst(AuthClaims.EmployeeId)?.Value, out var id) ? id : null;

    private DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);
}