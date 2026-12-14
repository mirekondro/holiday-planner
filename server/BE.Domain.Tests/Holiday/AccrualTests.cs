using BE.Domain.Employees;
using BE.Domain.Holiday;

namespace BE.Domain.Tests.Holiday;

public class AccrualTests
{
    private static readonly AccrualRules Rules = AccrualRules.BusinessEsbjerg;

    private static WorkSchedule PartTime20(DateOnly validFrom, DateOnly? validTo = null) =>
        new(validFrom, validTo,
        [
            new WorkDay(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(13, 0)),
            new WorkDay(DayOfWeek.Tuesday, new TimeOnly(8, 0), new TimeOnly(13, 0)),
            new WorkDay(DayOfWeek.Wednesday, new TimeOnly(8, 0), new TimeOnly(13, 0)),
            new WorkDay(DayOfWeek.Thursday, new TimeOnly(8, 0), new TimeOnly(13, 0))
        ]);

    private static Employment FullTimeFromSep2026() =>
        new(new DateOnly(2026, 9, 1), null, [WorkSchedule.FullTime(new DateOnly(2026, 9, 1))]);

    [Fact]
    public void FullTimeSchedule_Is37HoursPerWeek()
    {
        var schedule = WorkSchedule.FullTime(new DateOnly(2026, 9, 1));

        Assert.Equal(37m, schedule.WeeklyHours);
        Assert.Equal(7.5m, schedule.HoursOn(DayOfWeek.Tuesday));
        Assert.Equal(7m, schedule.HoursOn(DayOfWeek.Friday));
        Assert.Equal(0m, schedule.HoursOn(DayOfWeek.Saturday));
    }

    [Fact]
    public void Weeks1to5_FullTime_WholeEarningYear_Is185Hours()
    {
        var result = Accrual.Accrued(FullTimeFromSep2026(), HolidayAccount.Weeks1to5, 2026,
                                     new DateOnly(2027, 9, 1), Rules);

        Assert.Equal(185.00m, result);
    }

    [Fact]
    public void Week6_FullTime_WholeCalendarYear_Is37Hours()
    {
        var employment = new Employment(new DateOnly(2026, 1, 1), null, [WorkSchedule.FullTime(new DateOnly(2026, 1, 1))]);

        var result = Accrual.Accrued(employment, HolidayAccount.Week6, 2026, new DateOnly(2027, 1, 1), Rules);

        Assert.Equal(37.00m, result);
    }

    [Theory]
    [InlineData(2026, 9, 30, 0.00)]
    [InlineData(2026, 10, 1, 15.42)]
    [InlineData(2026, 11, 1, 30.83)]
    [InlineData(2027, 1, 1, 61.67)]
    public void Weeks1to5_IsCreditedAfterEachMonthEnds(int year, int month, int day, double expected)
    {
        var result = Accrual.Accrued(FullTimeFromSep2026(), HolidayAccount.Weeks1to5, 2026,
                                     new DateOnly(year, month, day), Rules);

        Assert.Equal((decimal)expected, result);
    }

    [Fact]
    public void Weeks1to5_PartTime20Hours_WholeYear_Is100Hours()
    {
        var employment = new Employment(new DateOnly(2026, 9, 1), null, [PartTime20(new DateOnly(2026, 9, 1))]);

        var result = Accrual.Accrued(employment, HolidayAccount.Weeks1to5, 2026, new DateOnly(2027, 9, 1), Rules);

        Assert.Equal(100.00m, result);
    }

    [Fact]
    public void Weeks1to5_StartMidMonth_CountsCalendarDays()
    {
        var employment = new Employment(new DateOnly(2026, 9, 16), null, [WorkSchedule.FullTime(new DateOnly(2026, 9, 16))]);

        var result = Accrual.Accrued(employment, HolidayAccount.Weeks1to5, 2026, new DateOnly(2026, 10, 1), Rules);

        Assert.Equal(7.71m, result);
    }

    [Fact]
    public void Week6_StartMidMonth_UsesAbout0Point103HoursPerDay()
    {
        var employment = new Employment(new DateOnly(2026, 9, 16), null, [WorkSchedule.FullTime(new DateOnly(2026, 9, 16))]);

        var result = Accrual.Accrued(employment, HolidayAccount.Week6, 2026, new DateOnly(2027, 1, 1), Rules);

        Assert.Equal(10.79m, result);
    }

    [Fact]
    public void Weeks1to5_LeavingMidMonth_StopsAccrual()
    {
        var employment = new Employment(new DateOnly(2026, 9, 1), new DateOnly(2027, 3, 15),
                                        [WorkSchedule.FullTime(new DateOnly(2026, 9, 1))]);

        var result = Accrual.Accrued(employment, HolidayAccount.Weeks1to5, 2026, new DateOnly(2027, 9, 1), Rules);

        Assert.Equal(100.21m, result);
    }

    [Fact]
    public void Weeks1to5_ScheduleChange_UsesTheScheduleValidInEachMonth()
    {
        var employment = new Employment(new DateOnly(2026, 9, 1), null,
        [
            WorkSchedule.FullTime(new DateOnly(2026, 9, 1), new DateOnly(2026, 12, 31)),
            PartTime20(new DateOnly(2027, 1, 1))
        ]);

        var result = Accrual.Accrued(employment, HolidayAccount.Weeks1to5, 2026, new DateOnly(2027, 9, 1), Rules);

        Assert.Equal(128.33m, result);
    }

    [Fact]
    public void Weeks1to5_BeforeEmployment_IsZero()
    {
        var result = Accrual.Accrued(FullTimeFromSep2026(), HolidayAccount.Weeks1to5, 2025,
                                     new DateOnly(2026, 9, 1), Rules);

        Assert.Equal(0m, result);
    }
}
