using BE.Domain.Employees;

namespace BE.Domain.Holiday;

public static class HolidayCostCalculator
{
    public static HolidayCost Calculate(Employment employment, DateOnly from, DateOnly to,
        IReadOnlySet<DateOnly> daysOff)
    {
        if (from > to)
            throw new ArgumentException("The start date must be on or before the end date.", nameof(from));
        
        var days = new List<HolidayCostDay>();

        for (var date = from; date <= to; date = date.AddDays(1))
            days.Add(new HolidayCostDay(date, HoursFor(employment, date, daysOff)));

        return new HolidayCost(days);
    }

    private static decimal HoursFor(Employment employment, DateOnly date, IReadOnlySet<DateOnly> daysOff)
    {
        if (daysOff.Contains(date) || !employment.IsEmployedOn(date))
            return 0m;
        
        var schedule = employment.ScheduleOn(date);
        return schedule?.HoursOn(date.DayOfWeek) ?? 0m;
    }
}