using BE.Domain.Employees;
using BE.Domain.Holiday;

namespace BE.Domain.Tests.Holiday;

public class HolidayBalanceReportTests
{
    private static Employment Anna() =>
        new(new DateOnly(2025, 9, 1), null, [WorkSchedule.FullTime(new DateOnly(2025, 9, 1))]);

    private static LedgerEntry Used(int earningYear, decimal hours) =>
        new(Guid.Empty, HolidayAccount.Weeks1to5, earningYear, new DateOnly(2026, 2, 2), LedgerEntryType.Usage, -hours);

    private static AccountBalance For(HolidayAccount account, DateOnly date, params LedgerEntry[] entries) =>
        HolidayBalanceReport.For(Anna(), account, date, entries, AccrualRules.BusinessEsbjerg);

    [Fact]
    public void Weeks1to5_ShowsAccruedUsedAndExpiry()
    {
        var balance = For(HolidayAccount.Weeks1to5, new DateOnly(2026, 3, 1), Used(2025, 15m));

        var year = Assert.Single(balance.EarningYears);
        Assert.Equal(2025, year.EarningYear);
        Assert.Equal(92.50m, year.Accrued);
        Assert.Equal(-15m, year.Ledger);
        Assert.Equal(new DateOnly(2026, 12, 31), year.ExpiresOn);
        Assert.Equal(77.50m, balance.Available);
        Assert.Equal(0m, balance.NotYetUsable);
    }

    [Fact]
    public void InAutumn_BothEarningYearsAreUsable()
    {
        var balance = For(HolidayAccount.Weeks1to5, new DateOnly(2026, 10, 1));

        Assert.Equal(new[] { 2025, 2026 }, balance.EarningYears.Select(y => y.EarningYear));
        Assert.Equal(200.42m, balance.Available);
    }

    [Fact]
    public void AfterNewYear_TheOldEarningYearHasExpired()
    {
        var balance = For(HolidayAccount.Weeks1to5, new DateOnly(2027, 1, 1));

        var year = Assert.Single(balance.EarningYears);
        Assert.Equal(2026, year.EarningYear);
        Assert.Equal(61.67m, balance.Available);
    }

    [Fact]
    public void Week6_EarnedHoursAreNotUsableBeforeMay()
    {
        var balance = For(HolidayAccount.Week6, new DateOnly(2026, 3, 1));

        Assert.Equal(0m, balance.Available);
        Assert.Equal(18.50m, balance.NotYetUsable);
    }

    [Fact]
    public void Projection_StartsOnTheGivenDayThenFirstOfEachMonth()
    {
        var points = HolidayBalanceReport.Projection(Anna(), new DateOnly(2026, 3, 15), 3, [], AccrualRules.BusinessEsbjerg);

        Assert.Equal(new[]
        {
            new BalancePoint(new DateOnly(2026, 3, 15), 92.50m, 0m),
            new BalancePoint(new DateOnly(2026, 4, 1), 107.92m, 0m),
            new BalancePoint(new DateOnly(2026, 5, 1), 123.33m, 12.33m),
            new BalancePoint(new DateOnly(2026, 6, 1), 138.75m, 12.33m),
        }, points);
    }
}