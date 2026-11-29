using BE.Domain.Employees;
using BE.Domain.Holiday;

namespace BE.Domain.Tests.Holiday;

public class HolidayRequestValidatorTests
{
    private static readonly IReadOnlySet<DateOnly> NoDaysOff = new HashSet<DateOnly>();
    private static readonly IReadOnlyList<LedgerEntry> NoEntries = [];

    private static Employment Anna() =>
        new(new DateOnly(2026, 9, 1), null, [WorkSchedule.FullTime(new DateOnly(2026, 9, 1))]);

    private static Employment FromJanuary2026() =>
        new(new DateOnly(2026, 1, 1), null, [WorkSchedule.FullTime(new DateOnly(2026, 1, 1))]);

    private static HolidayRequest Weeks1to5(DateOnly from, DateOnly to, DateOnly requestedOn, bool isMainHoliday = false) =>
        new(HolidayAccount.Weeks1to5, from, to, requestedOn, isMainHoliday);

    private static LedgerEntry Used(int earningYear, decimal hours) =>
        new(Guid.Empty, HolidayAccount.Weeks1to5, earningYear, new DateOnly(2026, 12, 1), LedgerEntryType.Usage, -hours);

    private static HolidayRequestValidation Validate(HolidayRequest request, Employment employment,
                                                     IReadOnlyList<LedgerEntry>? entries = null) =>
        HolidayRequestValidator.Validate(request, employment, entries ?? NoEntries, NoDaysOff,
                                         AccrualRules.BusinessEsbjerg, HolidayRequestRules.BusinessEsbjerg);

    [Fact]
    public void ValidRequest_HasNoErrors_AndReturnsTheCost()
    {
        var result = Validate(Weeks1to5(new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), new DateOnly(2026, 12, 1)), Anna());

        Assert.True(result.IsValid);
        Assert.Equal(37m, result.Cost!.TotalHours);
    }

    [Fact]
    public void EndBeforeStart_IsRejected()
    {
        var result = Validate(Weeks1to5(new DateOnly(2027, 2, 5), new DateOnly(2027, 2, 1), new DateOnly(2026, 12, 1)), Anna());

        Assert.Equal(new[] { HolidayRequestError.EndBeforeStart }, result.Errors);
        Assert.Null(result.Cost);
    }

    [Fact]
    public void OnlyWeekend_IsRejected()
    {
        var result = Validate(Weeks1to5(new DateOnly(2027, 2, 6), new DateOnly(2027, 2, 7), new DateOnly(2026, 12, 1)), Anna());

        Assert.Equal(new[] { HolidayRequestError.NoWorkingDays }, result.Errors);
    }

    [Fact]
    public void LessThanOneMonthNotice_IsRejected()
    {
        var result = Validate(Weeks1to5(new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), new DateOnly(2027, 1, 15)), Anna());

        Assert.Equal(new[] { HolidayRequestError.TooShortNotice }, result.Errors);
    }

    [Fact]
    public void ExactlyOneMonthNotice_IsEnough()
    {
        var result = Validate(Weeks1to5(new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), new DateOnly(2027, 1, 1)), Anna());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void MainHoliday_WithLessThanThreeMonthsNotice_IsRejected()
    {
        var result = Validate(Weeks1to5(new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 23), new DateOnly(2027, 5, 1), isMainHoliday: true), Anna());

        Assert.Equal(new[] { HolidayRequestError.TooShortNotice }, result.Errors);
    }

    [Fact]
    public void MainHoliday_ThreeWeeksInJuly_WithThreeMonthsNotice_IsValid()
    {
        var result = Validate(Weeks1to5(new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 23), new DateOnly(2027, 3, 1), isMainHoliday: true), Anna());

        Assert.True(result.IsValid);
        Assert.Equal(111m, result.Cost!.TotalHours);
    }

    [Fact]
    public void MainHoliday_InOctober_IsOutsideTheWindow()
    {
        var result = Validate(Weeks1to5(new DateOnly(2027, 10, 4), new DateOnly(2027, 10, 8), new DateOnly(2027, 6, 1), isMainHoliday: true), Anna());

        Assert.Equal(new[] { HolidayRequestError.MainHolidayOutsideWindow }, result.Errors);
    }

    [Fact]
    public void HolidayDebt_OfUpToOneWeek_IsAllowed()
    {
        var result = Validate(Weeks1to5(new DateOnly(2026, 10, 5), new DateOnly(2026, 10, 9), new DateOnly(2026, 9, 1)), Anna());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void HolidayDebt_OfMoreThanOneWeek_IsRejected()
    {
        var result = Validate(Weeks1to5(new DateOnly(2026, 10, 5), new DateOnly(2026, 10, 16), new DateOnly(2026, 9, 1)), Anna());

        Assert.Equal(new[] { HolidayRequestError.ExceedsHolidayDebt }, result.Errors);
    }

    [Fact]
    public void BalanceBelowZeroOnAugust31_IsRejected()
    {
        var result = Validate(Weeks1to5(new DateOnly(2027, 8, 2), new DateOnly(2027, 8, 6), new DateOnly(2027, 6, 1)), Anna(),
                              [Used(2026, 160m)]);

        Assert.Equal(new[] { HolidayRequestError.NegativeOnAugust31 }, result.Errors);
    }

    [Fact]
    public void OlderEarningYear_IsUsedFirst()
    {
        var result = Validate(Weeks1to5(new DateOnly(2027, 10, 4), new DateOnly(2027, 10, 15), new DateOnly(2027, 8, 1)), Anna(),
                              [Used(2026, 100m)]);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void OlderEarningYear_NotEnough_TheRestGoesBeyondTheDebtLimit()
    {
        var result = Validate(Weeks1to5(new DateOnly(2027, 10, 4), new DateOnly(2027, 10, 15), new DateOnly(2027, 8, 1)), Anna(),
                              [Used(2026, 180m)]);

        Assert.Equal(new[] { HolidayRequestError.ExceedsHolidayDebt }, result.Errors);
    }

    [Fact]
    public void Week6_NeedsNoNotice()
    {
        var request = new HolidayRequest(HolidayAccount.Week6, new DateOnly(2027, 6, 1), new DateOnly(2027, 6, 1),
                                         new DateOnly(2027, 5, 31), false);

        var result = Validate(request, FromJanuary2026());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Week6_BeforeTheHoursCanBeUsed_IsRejected()
    {
        var request = new HolidayRequest(HolidayAccount.Week6, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1),
                                         new DateOnly(2027, 1, 1), false);

        var result = Validate(request, FromJanuary2026());

        Assert.Equal(new[] { HolidayRequestError.InsufficientBalance }, result.Errors);
    }
}