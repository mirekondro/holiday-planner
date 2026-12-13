using BE.Domain.Holiday;

namespace BE.Domain.Tests.Holiday;

public class HolidayObstacleRulesTests
{
    // Holiday Monday 2 – Friday 13 March 2026, checked on 20 March.
    private static readonly DateOnly Start = new(2026, 3, 2);
    private static readonly DateOnly End = new(2026, 3, 13);
    private static readonly DateOnly Today = new(2026, 3, 20);
    private static readonly IReadOnlyDictionary<int, int> NoWaitingUsed = new Dictionary<int, int>();

    private static IReadOnlyList<HolidayObstacleError> Validate(
        DateOnly? sickFrom = null, DateOnly? sickTo = null, bool approved = true, bool cancelled = false,
        HolidayAccount account = HolidayAccount.Weeks1to5, bool documentation = true, bool week6SpecialCase = false,
        DateOnly? today = null, SickPeriod? registered = null) =>
        HolidayObstacleRules.Validate(
            new HolidayObstacleCase(approved, cancelled, account, Start, End,
                new SickPeriod(sickFrom ?? Start.AddDays(2), sickTo ?? Start.AddDays(4)), documentation, week6SpecialCase),
            registered is null ? Array.Empty<SickPeriod>() : new[] { registered }, today ?? Today);

    /// <summary>Every weekday from..to costs 7.5 h, weekends cost nothing (like the cost calculator returns them).</summary>
    private static List<HolidayCostDay> Days(DateOnly from, DateOnly to)
    {
        var days = new List<HolidayCostDay>();
        for (var d = from; d <= to; d = d.AddDays(1))
            days.Add(new HolidayCostDay(d, d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 0m : 7.5m));
        return days;
    }

    [Fact]
    public void IllnessDuringHolidayWithDocumentation_IsValid() => Assert.Empty(Validate());

    [Fact]
    public void KindIsDecidedByTheDates()
    {
        Assert.Equal(HolidayObstacleKind.IllBeforeStart, HolidayObstacleRules.KindOf(Start, Start));
        Assert.Equal(HolidayObstacleKind.IllBeforeStart, HolidayObstacleRules.KindOf(Start, Start.AddDays(-3)));
        Assert.Equal(HolidayObstacleKind.IllDuring, HolidayObstacleRules.KindOf(Start, Start.AddDays(1)));
    }

    [Fact]
    public void IllBeforeStart_DoesNotNeedDocumentation() =>
        Assert.Empty(Validate(sickFrom: Start.AddDays(-2), sickTo: Start.AddDays(1), documentation: false));

    [Fact]
    public void IllDuring_NeedsDocumentation() =>
        Assert.Contains(HolidayObstacleError.DocumentationRequired, Validate(documentation: false));

    [Fact]
    public void HolidayNotStartedYet_IsRejected() =>
        Assert.Contains(HolidayObstacleError.HolidayNotStarted, Validate(today: Start.AddDays(-1)));

    [Fact]
    public void OnlyApprovedAndNotCancelledHoliday()
    {
        Assert.Contains(HolidayObstacleError.NotAnApprovedHoliday, Validate(approved: false));
        Assert.Contains(HolidayObstacleError.HolidayCancelled, Validate(cancelled: true));
    }

    [Fact]
    public void ReversedPeriod_IsInvalid() =>
        Assert.Equal(new[] { HolidayObstacleError.SickPeriodInvalid }, Validate(sickFrom: Start.AddDays(4), sickTo: Start.AddDays(2)));

    [Fact]
    public void IllnessStartingInTheFuture_IsRejected() =>
        Assert.Contains(HolidayObstacleError.SickInFuture,
            Validate(sickFrom: Start.AddDays(3), today: Start.AddDays(2)));

    [Fact]
    public void PeriodOutsideTheHoliday_IsRejected()
    {
        Assert.Contains(HolidayObstacleError.OutsideHoliday, Validate(sickFrom: End.AddDays(1), sickTo: End.AddDays(3)));
        Assert.Contains(HolidayObstacleError.OutsideHoliday, Validate(sickFrom: Start.AddDays(-5), sickTo: Start.AddDays(-1)));
    }

    [Fact]
    public void Week6_NeedsSpecialCase()
    {
        Assert.Contains(HolidayObstacleError.Week6NeedsSpecialCase, Validate(account: HolidayAccount.Week6));
        Assert.Empty(Validate(account: HolidayAccount.Week6, week6SpecialCase: true));
    }

    [Fact]
    public void OverlapWithRegisteredIllness_IsRejected()
    {
        var registered = new SickPeriod(Start.AddDays(4), Start.AddDays(7));
        Assert.Contains(HolidayObstacleError.OverlapsRegisteredIllness, Validate(registered: registered));
        Assert.Empty(Validate(sickFrom: Start.AddDays(8), sickTo: Start.AddDays(9), registered: registered));
    }

    [Fact]
    public void IllBeforeStart_ReturnsEveryWorkingDay()
    {
        var days = HolidayObstacleRules.Calculate(HolidayObstacleKind.IllBeforeStart, HolidayAccount.Weeks1to5,
            Days(Start, Start.AddDays(6)), NoWaitingUsed);

        Assert.Equal(5, days.Count); // the weekend is not holiday
        Assert.All(days, d => Assert.True(d.Replaced));
    }

    [Fact]
    public void IllDuring_FirstFiveSickDaysAreNotReplaced()
    {
        // Tuesday 3 – Friday 13 March: 9 working days.
        var days = HolidayObstacleRules.Calculate(HolidayObstacleKind.IllDuring, HolidayAccount.Weeks1to5,
            Days(Start.AddDays(1), End), NoWaitingUsed);

        Assert.Equal(9, days.Count);
        Assert.Equal(5, days.Count(d => !d.Replaced));
        Assert.All(days.Take(5), d => Assert.False(d.Replaced)); // the first five, in date order
        Assert.Equal(30m, days.Where(d => d.Replaced).Sum(d => d.Hours));
    }

    [Fact]
    public void IllDuring_WaitingDaysAreCountedOverTheWholeHolidayYear()
    {
        var used = new Dictionary<int, int> { [2025] = 3 }; // 3 waiting days earlier in the holiday year 2025/26

        var days = HolidayObstacleRules.Calculate(HolidayObstacleKind.IllDuring, HolidayAccount.Weeks1to5,
            Days(Start.AddDays(1), Start.AddDays(4)), used);

        Assert.Equal(new[] { false, false, true, true }, days.Select(d => d.Replaced));
    }

    [Fact]
    public void IllDuring_NewHolidayYearStartsWithFiveNewWaitingDays()
    {
        var used = new Dictionary<int, int> { [2025] = 5 };
        var daysAcrossNewYear = Days(new DateOnly(2026, 8, 31), new DateOnly(2026, 9, 1)); // Monday + Tuesday

        var days = HolidayObstacleRules.Calculate(HolidayObstacleKind.IllDuring, HolidayAccount.Weeks1to5, daysAcrossNewYear, used);

        Assert.Equal(new[] { true, false }, days.Select(d => d.Replaced)); // 31 Aug still 2025/26, 1 Sep is a new year
    }

    [Fact]
    public void Week6SpecialCase_IsSuspendedWithoutWaitingDays()
    {
        var days = HolidayObstacleRules.Calculate(HolidayObstacleKind.IllDuring, HolidayAccount.Week6,
            Days(Start.AddDays(1), Start.AddDays(3)), NoWaitingUsed);

        Assert.All(days, d => Assert.True(d.Replaced));
    }

    [Fact]
    public void SplitReturn_GivesBackToTheNewestEarningYearFirst_AndNeverMoreThanUsed()
    {
        var stillUsed = new List<HolidayAllocation> { new(2024, 10m), new(2025, 20m) };

        Assert.Equal(new[] { new HolidayAllocation(2025, 20m), new HolidayAllocation(2024, 5m) },
            HolidayObstacleRules.SplitReturn(25m, stillUsed));
        Assert.Equal(30m, HolidayObstacleRules.SplitReturn(100m, stillUsed).Sum(a => a.Hours));
    }
}
