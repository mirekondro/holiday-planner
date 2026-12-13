using BE.Domain.Employees;
using BE.Domain.Holiday;
using BE.Domain.Rules;

namespace BE.Domain.Tests.Rules;

public class RuleBookTests
{
    private static readonly DateOnly Today = new(2026, 12, 13);

    private static Employment Anna() =>
        new(new DateOnly(2025, 9, 1), null, [WorkSchedule.FullTime(new DateOnly(2025, 9, 1))]);

    [Fact]
    public void WithoutStoredValues_TheBusinessEsbjergDefaultsApply()
    {
        Assert.Equal(3m, RuleBook.ValueOn([], RuleKey.MainHolidayNoticeMonths, Today));
        Assert.Equal(HolidayRequestRules.BusinessEsbjerg, RuleBook.Requests([], Today));
    }

    [Fact]
    public void ValueOn_ReturnsTheLatestValueAlreadyValidOnTheDate()
    {
        RuleValue[] values =
        [
            new(RuleKey.MainHolidayNoticeMonths, 2m, new DateOnly(2027, 1, 1)),
            new(RuleKey.MainHolidayNoticeMonths, 4m, new DateOnly(2028, 1, 1)),
        ];

        Assert.Equal(3m, RuleBook.ValueOn(values, RuleKey.MainHolidayNoticeMonths, new DateOnly(2026, 12, 31)));
        Assert.Equal(2m, RuleBook.ValueOn(values, RuleKey.MainHolidayNoticeMonths, new DateOnly(2027, 6, 1)));
        Assert.Equal(4m, RuleBook.ValueOn(values, RuleKey.MainHolidayNoticeMonths, new DateOnly(2028, 1, 1)));
    }

    [Fact]
    public void Requests_UsesTheValuesValidOnTheDate()
    {
        RuleValue[] values = [new(RuleKey.MainHolidayNoticeMonths, 4m, new DateOnly(2027, 1, 1))];

        Assert.Equal(new HolidayRequestRules(4, 1, 5, 9, 1m), RuleBook.Requests(values, new DateOnly(2027, 2, 1)));
    }

    [Fact]
    public void AccrualChangeInTheMiddleOfAnEarningYear_AppliesFromTheNextEarningYear()
    {
        RuleValue[] values = [new(RuleKey.Weeks1to5HoursPerYear, 200m, new DateOnly(2027, 3, 1))];
        var rules = RuleBook.Accrual(values);

        Assert.Equal(185.00m, Accrual.Accrued(Anna(), HolidayAccount.Weeks1to5, 2026, new DateOnly(2027, 9, 1), rules));
        Assert.Equal(200.00m, Accrual.Accrued(Anna(), HolidayAccount.Weeks1to5, 2027, new DateOnly(2028, 9, 1), rules));
    }

    [Fact]
    public void Validate_NewValueMustStartInTheFuture()
    {
        Assert.Equal([RuleError.ValidFromNotInFuture], RuleBook.Validate(RuleKey.MainHolidayNoticeMonths, 3m, Today, Today));
        Assert.Empty(RuleBook.Validate(RuleKey.MainHolidayNoticeMonths, 3m, Today.AddDays(1), Today));
    }

    [Theory]
    [InlineData(RuleKey.MainHolidayFirstMonth, 13)]
    [InlineData(RuleKey.MainHolidayNoticeMonths, 2.5)]
    [InlineData(RuleKey.FullTimeWeeklyHours, 0)]
    public void Validate_ValueOutsideTheLimits_IsRejected(RuleKey key, decimal value)
    {
        Assert.Equal([RuleError.ValueOutOfRange], RuleBook.Validate(key, value, Today.AddDays(1), Today));
    }
}