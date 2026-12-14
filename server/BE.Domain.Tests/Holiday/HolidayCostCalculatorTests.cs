using BE.Domain.Employees;
using BE.Domain.Holiday;

namespace BE.Domain.Tests.Holiday;

public class HolidayCostCalculatorTests
{
    private static readonly IReadOnlySet<DateOnly> NoDaysOff = new HashSet<DateOnly>();

    private static WorkSchedule PartTime20(DateOnly validFrom, DateOnly? validTo = null) =>
        new(validFrom, validTo,
        [
            new WorkDay(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(13, 0)),
            new WorkDay(DayOfWeek.Tuesday, new TimeOnly(8, 0), new TimeOnly(13, 0)),
            new WorkDay(DayOfWeek.Wednesday, new TimeOnly(8, 0), new TimeOnly(13, 0)),
            new WorkDay(DayOfWeek.Thursday, new TimeOnly(8, 0), new TimeOnly(13, 0))
        ]);

    private static Employment FullTime() =>
        new(new DateOnly(2026, 1, 1), null, [WorkSchedule.FullTime(new DateOnly(2026, 1, 1))]);

    [Fact]
    public void FullWeek_FullTime_Is37Hours()
    {
        var result = HolidayCostCalculator.Calculate(FullTime(), new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), NoDaysOff);

        Assert.Equal(37m, result.TotalHours);
        Assert.Equal(5, result.Days.Count);
    }

    [Theory]
    [InlineData(2027, 2, 5, 7.0)]
    [InlineData(2027, 2, 2, 7.5)]
    public void SingleDay_CostsTheHoursOfThatWeekday(int year, int month, int day, double expected)
    {
        var date = new DateOnly(year, month, day);

        var result = HolidayCostCalculator.Calculate(FullTime(), date, date, NoDaysOff);

        Assert.Equal((decimal)expected, result.TotalHours);
    }

    [Fact]
    public void Weekend_CostsNothing()
    {
        var result = HolidayCostCalculator.Calculate(FullTime(), new DateOnly(2027, 2, 5), new DateOnly(2027, 2, 8), NoDaysOff);

        Assert.Equal(14.5m, result.TotalHours);
        Assert.Equal(0m, result.Days.Single(d => d.Date == new DateOnly(2027, 2, 6)).Hours);
        Assert.Equal(0m, result.Days.Single(d => d.Date == new DateOnly(2027, 2, 7)).Hours);
    }

    [Fact]
    public void DaysOff_CostNothing()
    {
        var daysOff = new HashSet<DateOnly> { new(2026, 12, 24), new(2026, 12, 25) };

        var result = HolidayCostCalculator.Calculate(FullTime(), new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 25), daysOff);

        Assert.Equal(22.5m, result.TotalHours);
    }

    [Fact]
    public void PartTime_UsesTheEmployeesOwnSchedule()
    {
        var employment = new Employment(new DateOnly(2026, 1, 1), null, [PartTime20(new DateOnly(2026, 1, 1))]);

        var result = HolidayCostCalculator.Calculate(employment, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), NoDaysOff);

        Assert.Equal(20m, result.TotalHours);
    }

    [Fact]
    public void ScheduleChangeDuringHoliday_UsesTheScheduleValidOnEachDay()
    {
        var employment = new Employment(new DateOnly(2026, 1, 1), null,
        [
            WorkSchedule.FullTime(new DateOnly(2026, 1, 1), new DateOnly(2027, 2, 2)),
            PartTime20(new DateOnly(2027, 2, 3))
        ]);

        var result = HolidayCostCalculator.Calculate(employment, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), NoDaysOff);

        Assert.Equal(25m, result.TotalHours);
    }

    [Fact]
    public void DaysAfterEmploymentEnds_CostNothing()
    {
        var employment = new Employment(new DateOnly(2026, 1, 1), new DateOnly(2027, 2, 3),
                                        [WorkSchedule.FullTime(new DateOnly(2026, 1, 1))]);

        var result = HolidayCostCalculator.Calculate(employment, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), NoDaysOff);

        Assert.Equal(22.5m, result.TotalHours);
    }

    [Fact]
    public void StartAfterEnd_Throws() =>
        Assert.Throws<ArgumentException>(() =>
            HolidayCostCalculator.Calculate(FullTime(), new DateOnly(2027, 2, 5), new DateOnly(2027, 2, 1), NoDaysOff));
}