using BE.Domain.Employees;

namespace BE.Domain.Holiday;

public static class HolidayBalance
{
    public static IReadOnlyList<int> UsableEarningYears(HolidayAccount account, DateOnly date)
    {
        var current = HolidayYear.EarningYearFor(account, date);

        return Enumerable.Range(current - 2, 3)
            .Where(year => HolidayYear.UsageStart(account, year) <= date && date <= HolidayYear.UsageEnd(account, year))
            .ToList();
    }

    public static decimal InEarningYear(Employment employment, HolidayAccount account, int earningYear,
        DateOnly asOf, IReadOnlyList<LedgerEntry> entries, AccrualRules rules) =>
        Accrual.Accrued(employment, account, earningYear, asOf, rules) + Ledger.Sum(entries, account, earningYear);

    public static decimal Available(Employment employment, HolidayAccount account, DateOnly date,
        IReadOnlyList<LedgerEntry> entries, AccrualRules rules) =>
        UsableEarningYears(account, date)
            .Sum(year => InEarningYear(employment, account, year, date, entries, rules));
}