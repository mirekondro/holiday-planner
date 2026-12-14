using BE.Domain.Employees;
using BE.Domain.Holiday;

namespace BE.Domain.Tests.Holiday;

public class ScheduleConversionTests
{
    private static readonly DateOnly Change = new(2027, 3, 1);

    private static Employment Anna() =>
        new(new DateOnly(2025, 9, 1), null, [WorkSchedule.FullTime(new DateOnly(2025, 9, 1))]);

    private static IReadOnlyList<ScheduleConversionEntry> Convert(decimal oldHours, decimal newHours) =>
        ScheduleConversion.Convert(Anna(), Change, oldHours, newHours, [], AccrualRules.BusinessEsbjerg);

    [Fact]
    public void FullTimeToTwentyHours_KeepsTheNumberOfDays()
    {
        var weeks1to5 = Convert(37m, 20m).Single(e => e.Account == HolidayAccount.Weeks1to5);

        Assert.Equal(2026, weeks1to5.EarningYear);
        Assert.Equal(-42.50m, weeks1to5.Hours);
    }

    [Fact]
    public void Week6_EveryOpenEarningYearIsConverted()
    {
        var week6 = Convert(37m, 20m).Where(e => e.Account == HolidayAccount.Week6).ToList();

        Assert.Equal(new[] { 2025, 2026, 2027 }, week6.Select(e => e.EarningYear));
        Assert.Equal(-17.00m, week6.Single(e => e.EarningYear == 2026).Hours);
    }

    [Fact]
    public void SameWeeklyHours_ChangesNothing() =>
        Assert.Empty(Convert(37m, 37m));

    [Fact]
    public void FromPartTimeToFullTime_AddsHours()
    {
        var weeks1to5 = Convert(20m, 37m).Single(e => e.Account == HolidayAccount.Weeks1to5);

        Assert.Equal(78.63m, weeks1to5.Hours);
    }
}
