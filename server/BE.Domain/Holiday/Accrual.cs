using BE.Domain.Employees;

namespace BE.Domain.Holiday;

public static class Accrual
{
    private const decimal DaysInPartialMonth = 30m;

    public static decimal Accrued(Employment employment, HolidayAccount account, int earningYear,
                                  DateOnly asOf, AccrualRules rules)
    {
        rules = rules.ForEarningYear(account, earningYear);
        
        var fullTimeMonthlyHours = rules.HoursPerYear(account) / 12m;

        var earningEnd = HolidayYear.EarningEnd(account, earningYear);
        var monthStart = HolidayYear.EarningStart(account, earningYear);
        var total = 0m;

        while (monthStart <= earningEnd)
        {
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            if (monthEnd >= asOf)
                break;

            total += fullTimeMonthlyHours * MonthShare(employment, monthStart, monthEnd, rules.FullTimeWeeklyHours);
            monthStart = monthStart.AddMonths(1);
        }

        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    private static decimal MonthShare(Employment employment, DateOnly monthStart, DateOnly monthEnd,
                                      decimal fullTimeWeeklyHours)
    {
        var daysInMonth = monthEnd.Day;
        var employedDays = 0;
        var weightSum = 0m;

        for (var day = monthStart; day <= monthEnd; day = day.AddDays(1))
        {
            if (!employment.IsEmployedOn(day))
                continue;

            employedDays++;
            var schedule = employment.ScheduleOn(day);
            if (schedule is not null)
                weightSum += schedule.WeeklyHours / fullTimeWeeklyHours;
        }

        if (employedDays == 0)
            return 0m;

        var divisor = employedDays == daysInMonth ? daysInMonth : DaysInPartialMonth;
        return weightSum / divisor;
    }
}
