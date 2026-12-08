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
        var pending = await db.Requests
            .Where(r => r.EmployeeId == employeeId
                        && r.Status == nameof(RequestStatus.Pending)
                        && r.Type == nameof(RequestType.Holiday))
            .ToListAsync();

        var accounts = Accounts
            .Select(account => BalanceMapping.ToDto(
                HolidayBalanceReport.For(employment, account, date, entries, AccrualRules.BusinessEsbjerg),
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

        return HolidayBalanceReport.Projection(employment, Today(), months, entries, AccrualRules.BusinessEsbjerg)
            .Select(BalanceMapping.ToDto)
            .ToList();
    }

    private Guid? CurrentEmployeeId() =>
        Guid.TryParse(User.FindFirst(AuthClaims.EmployeeId)?.Value, out var id) ? id : null;

    private DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);
}