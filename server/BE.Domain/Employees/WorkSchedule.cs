namespace BE.Domain.Employees;

public record WorkDay(DayOfWeek Day, TimeOnly Start, TimeOnly End)
{
    public decimal Hours => (decimal)(End - Start).TotalMinutes / 60m;
}

public record WorkSchedule(DateOnly ValidFrom, DateOnly? ValidTo, IReadOnlyList<WorkDay> Days)
{
    public decimal WeeklyHours => Days.Sum(d => d.Hours);

    public decimal HoursOn(DayOfWeek day) => Days.Where(d => d.Day == day).Sum(d => d.Hours);

    public bool AppliesOn(DateOnly date) => date >= ValidFrom && (ValidTo is null || date <= ValidTo);

    public static WorkSchedule FullTime(DateOnly validFrom, DateOnly? validTo = null) =>
        new(validFrom, validTo,
        [
            new WorkDay(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(15, 30)),
            new WorkDay(DayOfWeek.Tuesday, new TimeOnly(8, 0), new TimeOnly(15, 30)),
            new WorkDay(DayOfWeek.Wednesday, new TimeOnly(8, 0), new TimeOnly(15, 30)),
            new WorkDay(DayOfWeek.Thursday, new TimeOnly(8, 0), new TimeOnly(15, 30)),
            new WorkDay(DayOfWeek.Friday, new TimeOnly(8, 0), new TimeOnly(15, 0))
        ]);
}
