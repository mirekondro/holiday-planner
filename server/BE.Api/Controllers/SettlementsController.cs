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
[Route("api/settlements")]
[Authorize(Policy = Policies.Accountant)]
public class SettlementsController(AppDataConnection db, TimeProvider time) : ControllerBase
{
    [HttpGet("{employeeId:guid}")]
    [ProducesResponseType<SettlementDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SettlementDto>> Preview(Guid employeeId, [FromQuery] DateOnly? on)
    {
        var date = on ?? Today();
        var items = await ItemsAsync(employeeId, date);
        if (items is null)
            return NotFound();

        return new SettlementDto(employeeId, date, items.Value.End, items.Value.Items.Select(ToDto).ToList());
    }

    [HttpPost("{employeeId:guid}")]
    [ProducesResponseType<List<SettlementItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<SettlementItemDto>>> Record(Guid employeeId)
    {
        var today = Today();
        var items = await ItemsAsync(employeeId, today);
        if (items is null)
            return NotFound();

        var now = time.GetUtcNow();

        await using (var tx = await db.BeginTransactionAsync())
        {
            foreach (var item in items.Value.Items)
            {
                await db.InsertAsync(new LedgerEntryEntity
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = employeeId,
                    Account = item.Account.ToString(),
                    EarningYear = item.EarningYear,
                    EntryDate = today,
                    Type = item.Kind == SettlementKind.Payout
                        ? nameof(LedgerEntryType.PayoutFlag)
                        : nameof(LedgerEntryType.Expiry),
                    Hours = -item.Hours,
                    Note = item.Kind == SettlementKind.Payout
                        ? $"Flagged for payout ({item.Reason})"
                        : "Unused first four weeks, reported to the holiday fund",
                    CreatedAt = now,
                });
            }

            await tx.CommitAsync();
        }

        return items.Value.Items.Select(ToDto).ToList();
    }

    private async Task<(DateOnly? End, IReadOnlyList<SettlementItem> Items)?> ItemsAsync(Guid employeeId, DateOnly date)
    {
        var employment = await db.LoadEmploymentAsync(employeeId);
        if (employment is null)
            return null;

        var entries = await db.LoadLedgerAsync(employeeId);
        var items = Settlement.For(employment, date, entries, await db.LoadAccrualRulesAsync());

        return (employment.End, items);
    }

    private static SettlementItemDto ToDto(SettlementItem i) => new(i.Account, i.EarningYear, i.Kind, i.Reason, i.Hours);

    private DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);
}
