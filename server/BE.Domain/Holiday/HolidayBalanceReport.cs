using BE.Domain.Employees;

namespace BE.Domain.Holiday;

public record EarningYearBalance(int EarningYear, DateOnly EarnedFrom, DateOnly EarnedTo, DateOnly UsableFrom,
    DateOnly ExpiresOn, decimal Accrued, decimal Ledger, decimal Balance);

public record AccountBalance(HolidayAccount Account, decimal Available, decimal NotYetUsable,
    IReadOnlyList<EarningYearBalance> EarningYears);

public record BalancePoint(DateOnly Date, decimal Weeks1to5, decimal Week6);

public static class HolidayBalanceReport
{
    public static AccountBalance For(Employment employment, HolidayAccount account, DateOnly date,
        IReadOnlyList<LedgerEntry> entries, AccrualRules rules)
    {
        var usable = HolidayBalance.UsableEarningYears(account, date)
            .Select(year => EarningYear(employment, account, year, date, entries, rules))
            .ToList();

        var current = HolidayYear.EarningYearFor(account, date);
        var notYetUsable = Enumerable.Range(current - 1, 2)
            .Where(year => HolidayYear.UsageStart(account, year) > date)
            .Sum(year => HolidayBalance.InEarningYear(employment, account, year, date, entries, rules));

        return new AccountBalance(account, usable.Sum(y => y.Balance), notYetUsable, usable);
    }

    public static IReadOnlyList<BalancePoint> Projection(Employment employment, DateOnly from, int months,
        IReadOnlyList<LedgerEntry> entries, AccrualRules rules)
    {
        var firstOfMonth = new DateOnly(from.Year, from.Month, 1);
        var dates = new List<DateOnly> { from };
        dates.AddRange(Enumerable.Range(1, months).Select(i => firstOfMonth.AddMonths(i)));

        return dates
            .Select(date => new BalancePoint(date,
                HolidayBalance.Available(employment, HolidayAccount.Weeks1to5, date, entries, rules),
                HolidayBalance.Available(employment, HolidayAccount.Week6, date, entries, rules)))
            .ToList();
    }

    private static EarningYearBalance EarningYear(Employment employment, HolidayAccount account, int year,
        DateOnly date, IReadOnlyList<LedgerEntry> entries, AccrualRules rules)
    {
        var accrued = Accrual.Accrued(employment, account, year, date, rules);
        var ledger = Ledger.Sum(entries, account, year);

        return new EarningYearBalance(year,
            HolidayYear.EarningStart(account, year), HolidayYear.EarningEnd(account, year),
            HolidayYear.UsageStart(account, year), HolidayYear.UsageEnd(account, year),
            accrued, ledger, accrued + ledger);
    }
}