namespace BE.Domain.Holiday;

public enum BalanceWarningKind
{
    /// <summary>Weeks 1–5 hours whose usage period ends soon. The first 4 weeks must be taken as time off;
    /// up to 1 week can be transferred by written agreement, otherwise it is paid out.</summary>
    MustBeTakenSoon,

    /// <summary>Week-6 hours whose usage period (until 30 April) ends soon. Not taken or transferred = paid out.</summary>
    PayoutSoon,

    /// <summary>The account is negative (holiday debt, max 1 week, must be 0 or more on 31 August).</summary>
    Debt,
}

public record BalanceWarning(BalanceWarningKind Kind, HolidayAccount Account, DateOnly On, decimal Hours);

/// <summary>What accounting has to act on, derived from a balance report (pure, unit tested).</summary>
public static class BalanceWarnings
{
    /// <summary>How far ahead an expiry date is flagged.</summary>
    public const int DaysAhead = 90;

    public static IReadOnlyList<BalanceWarning> For(AccountBalance balance, DateOnly date)
    {
        var warnings = new List<BalanceWarning>();

        foreach (var year in balance.EarningYears.Where(y => y.Balance > 0 && y.ExpiresOn.DayNumber - date.DayNumber <= DaysAhead))
        {
            var kind = balance.Account == HolidayAccount.Week6 ? BalanceWarningKind.PayoutSoon : BalanceWarningKind.MustBeTakenSoon;
            warnings.Add(new BalanceWarning(kind, balance.Account, year.ExpiresOn, year.Balance));
        }

        if (balance.Available < 0)
            warnings.Add(new BalanceWarning(BalanceWarningKind.Debt, balance.Account, date, balance.Available));

        return warnings.OrderBy(w => w.On).ToList();
    }
}
