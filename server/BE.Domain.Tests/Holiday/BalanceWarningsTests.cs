using BE.Domain.Holiday;

namespace BE.Domain.Tests.Holiday;

public class BalanceWarningsTests
{
    private static readonly DateOnly Today = new(2026, 11, 1);

    private static EarningYearBalance Year(int year, DateOnly expiresOn, decimal balance) =>
        new(year, new DateOnly(year, 9, 1), new DateOnly(year + 1, 8, 31), new DateOnly(year, 9, 1), expiresOn, balance, 0, balance);

    private static AccountBalance Account(HolidayAccount account, params EarningYearBalance[] years) =>
        new(account, years.Sum(y => y.Balance), 0, years);

    [Fact]
    public void Weeks1to5_ExpiringWithin90Days_MustBeTakenSoon()
    {
        var balance = Account(HolidayAccount.Weeks1to5,
            Year(2025, new DateOnly(2026, 12, 31), 30m), // expires in 60 days
            Year(2026, new DateOnly(2027, 12, 31), 50m)); // still a long way off

        var warning = Assert.Single(BalanceWarnings.For(balance, Today));

        Assert.Equal(BalanceWarningKind.MustBeTakenSoon, warning.Kind);
        Assert.Equal(new DateOnly(2026, 12, 31), warning.On);
        Assert.Equal(30m, warning.Hours);
    }

    [Fact]
    public void Week6_ExpiringSoon_IsPaidOut()
    {
        var balance = Account(HolidayAccount.Week6, Year(2025, new DateOnly(2027, 1, 15), 15m));

        Assert.Equal(BalanceWarningKind.PayoutSoon, Assert.Single(BalanceWarnings.For(balance, Today)).Kind);
    }

    [Fact]
    public void UsedUpBalance_IsNotFlagged()
    {
        var balance = Account(HolidayAccount.Weeks1to5, Year(2025, new DateOnly(2026, 12, 31), 0m));

        Assert.Empty(BalanceWarnings.For(balance, Today));
    }

    [Fact]
    public void NegativeAvailable_IsDebt()
    {
        var balance = Account(HolidayAccount.Weeks1to5, Year(2026, new DateOnly(2027, 12, 31), -15m));

        var warning = Assert.Single(BalanceWarnings.For(balance, Today));
        Assert.Equal(BalanceWarningKind.Debt, warning.Kind);
        Assert.Equal(-15m, warning.Hours);
    }
}
