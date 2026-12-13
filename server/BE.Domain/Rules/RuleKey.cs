namespace BE.Domain.Rules;

public enum RuleKey
{
    FullTimeWeeklyHours,
    Weeks1to5HoursPerYear,
    Week6HoursPerYear,
    MainHolidayNoticeMonths,
    OtherHolidayNoticeMonths,
    MainHolidayFirstMonth,
    MainHolidayLastMonth,
    MaxHolidayDebtWeeks,
}

public enum RuleError
{
    ValidFromNotInFuture,
    ValueOutOfRange,
}

public record RuleValue(RuleKey Key, decimal Value, DateOnly ValidFrom);