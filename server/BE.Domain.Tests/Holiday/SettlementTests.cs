using BE.Domain.Employees;
using BE.Domain.Holiday;

namespace BE.Domain.Tests.Holiday;

public class SettlementTests
{
    private static readonly DateOnly Start = new(2025, 9, 1);

    private static Employment Anna(DateOnly? end = null) => new(Start, end, [WorkSchedule.FullTime(Start)]);

    private static LedgerEntry Used(int earningYear, decimal hours) =>
        new(Guid.Empty, HolidayAccount.Weeks1to5, earningYear, new DateOnly(2026, 7, 6), LedgerEntryType.Usage, -hours);

    private static IReadOnlyList<SettlementItem> For(Employment employment, DateOnly date, params LedgerEntry[] entries) =>
        Settlement.For(employment, date, entries, AccrualRules.BusinessEsbjerg);

    [Fact]
    public void WhileTheYearCanStillBeUsed_NothingIsSettled() =>
        Assert.Empty(For(Anna(), new DateOnly(2026, 12, 31), Used(2025, 100m)));

    [Fact]
    public void Weeks1to5_AfterThe31December_TheFifthWeekIsPaidOutAndTheRestGoesToTheHolidayFund()
    {
        var items = For(Anna(), new DateOnly(2027, 1, 1), Used(2025, 100m));

        Assert.Equal(
            new[]
            {
                new SettlementItem(HolidayAccount.Weeks1to5, 2025, SettlementKind.Payout, SettlementReason.Expired, 37.00m),
                new SettlementItem(HolidayAccount.Weeks1to5, 2025, SettlementKind.HolidayFund, SettlementReason.Expired, 48.00m),
            },
            items);
    }

    [Fact]
    public void Week6_AfterThe30April_IsPaidOut()
    {
        var week6 = For(Anna(), new DateOnly(2027, 5, 1)).Where(i => i.Account == HolidayAccount.Week6);

        Assert.Equal(
            new[] { new SettlementItem(HolidayAccount.Week6, 2025, SettlementKind.Payout, SettlementReason.Expired, 12.33m) },
            week6);
    }

    [Fact]
    public void Week6_OnThe30April_IsStillUsable() =>
        Assert.DoesNotContain(For(Anna(), new DateOnly(2027, 4, 30)), i => i.Account == HolidayAccount.Week6);

    [Fact]
    public void Leaving_EveryRemainingHourIsFlaggedForPayout()
    {
        var items = For(Anna(new DateOnly(2026, 10, 31)), new DateOnly(2026, 11, 1));

        Assert.All(items, i => Assert.Equal(SettlementKind.Payout, i.Kind));
        Assert.All(items, i => Assert.Equal(SettlementReason.Leaving, i.Reason));
        Assert.Equal(215.83m, items.Where(i => i.Account == HolidayAccount.Weeks1to5).Sum(i => i.Hours));
    }

    [Fact]
    public void AfterSettling_TheBalanceIsZeroAndNothingIsLeft()
    {
        var date = new DateOnly(2027, 1, 1);
        var items = For(Anna(), date, Used(2025, 100m));
        var settled = items
            .Select(i => new LedgerEntry(Guid.Empty, i.Account, i.EarningYear, date,
                i.Kind == SettlementKind.Payout ? LedgerEntryType.PayoutFlag : LedgerEntryType.Expiry, -i.Hours))
            .Append(Used(2025, 100m))
            .ToArray();

        Assert.Empty(For(Anna(), date, settled));
    }
}
