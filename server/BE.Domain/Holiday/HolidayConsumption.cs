using BE.Domain.Employees;

namespace BE.Domain.Holiday;

public record HolidayAllocation(int EarningYear, decimal Hours);

public static class HolidayConsumption
{
    public static IReadOnlyList<HolidayAllocation> Allocate(Employment employment, HolidayAccount account, DateOnly date,
        decimal hours, IReadOnlyList<LedgerEntry> entries, AccrualRules rules)
    {
        var years = HolidayBalance.UsableEarningYears(account, date);
        if (years.Count == 0)
            throw new InvalidOperationException($"No earning year of {account} can be used on {date}.");

        var allocations = new List<HolidayAllocation>();
        var remaining = hours;

        foreach (var year in years.Take(years.Count - 1))
        {
            var available = Math.Max(0m, HolidayBalance.InEarningYear(employment, account, year, date, entries, rules));
            var taken = Math.Min(remaining, available);

            if (taken > 0m)
            {
                allocations.Add(new HolidayAllocation(year, taken));
                remaining -= taken;
            }
        }

        if (remaining > 0m)
            allocations.Add(new HolidayAllocation(years[^1], remaining));

        return allocations;
    }
}