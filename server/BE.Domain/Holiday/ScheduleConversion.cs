using BE.Domain.Employees;

namespace BE.Domain.Holiday;

public record ScheduleConversionEntry(HolidayAccount Account, int EarningYear, decimal Hours);

public static class ScheduleConversion
{
    private static readonly HolidayAccount[] Accounts = [HolidayAccount.Weeks1to5, HolidayAccount.Week6];

    public static IReadOnlyList<ScheduleConversionEntry> Convert(Employment employment, DateOnly date,
        decimal oldWeeklyHours, decimal newWeeklyHours, IReadOnlyList<LedgerEntry> entries, AccrualRules rules)
    {
        if (oldWeeklyHours <= 0m || newWeeklyHours <= 0m || oldWeeklyHours == newWeeklyHours)
            return [];

        var result = new List<ScheduleConversionEntry>();

        foreach (var account in Accounts)
        {
            var current = HolidayYear.EarningYearFor(account, date);
            var openYears = Enumerable.Range(current - 2, 3)
                .Where(year => HolidayYear.EarningStart(account, year) <= date && HolidayYear.UsageEnd(account, year) >= date);

            foreach (var year in openYears)
            {
                var balance = HolidayBalance.InEarningYear(employment, account, year, date, entries, rules);
                var converted = Math.Round(balance * newWeeklyHours / oldWeeklyHours, 2, MidpointRounding.AwayFromZero);
                var change = converted - balance;

                if (change != 0m)
                    result.Add(new ScheduleConversionEntry(account, year, change));
            }
        }

        return result;
    }
}
