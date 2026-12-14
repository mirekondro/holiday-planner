using BE.Domain.Holiday;

namespace BE.Domain.Rules;

public static class RuleBook
{
    public static IReadOnlyDictionary<RuleKey, decimal> Defaults { get; } = new Dictionary<RuleKey, decimal>
    {
        [RuleKey.FullTimeWeeklyHours] = 37m,
        [RuleKey.Weeks1to5HoursPerYear] = 185m,
        [RuleKey.Week6HoursPerYear] = 37m,
        [RuleKey.MainHolidayNoticeMonths] = 3m,
        [RuleKey.OtherHolidayNoticeMonths] = 1m,
        [RuleKey.MainHolidayFirstMonth] = 5m,
        [RuleKey.MainHolidayLastMonth] = 9m,
        [RuleKey.MaxHolidayDebtWeeks] = 1m,
    };

    private static readonly Dictionary<RuleKey, (decimal Min, decimal Max, bool Whole)> Limits = new()
    {
        [RuleKey.FullTimeWeeklyHours] = (1m, 60m, false),
        [RuleKey.Weeks1to5HoursPerYear] = (0m, 500m, false),
        [RuleKey.Week6HoursPerYear] = (0m, 100m, false),
        [RuleKey.MainHolidayNoticeMonths] = (0m, 12m, true),
        [RuleKey.OtherHolidayNoticeMonths] = (0m, 12m, true),
        [RuleKey.MainHolidayFirstMonth] = (1m, 12m, true),
        [RuleKey.MainHolidayLastMonth] = (1m, 12m, true),
        [RuleKey.MaxHolidayDebtWeeks] = (0m, 5m, false),
    };

    private static readonly RuleKey[] AccrualKeys =
        [RuleKey.FullTimeWeeklyHours, RuleKey.Weeks1to5HoursPerYear, RuleKey.Week6HoursPerYear];

    public static decimal ValueOn(IEnumerable<RuleValue> values, RuleKey key, DateOnly date) =>
        values.Where(v => v.Key == key && v.ValidFrom <= date)
            .OrderByDescending(v => v.ValidFrom)
            .Select(v => (decimal?)v.Value)
            .FirstOrDefault() ?? Defaults[key];

    public static AccrualRules Accrual(IReadOnlyList<RuleValue> values)
    {
        var changes = values
            .Where(v => AccrualKeys.Contains(v.Key))
            .Select(v => v.ValidFrom)
            .Distinct()
            .Order()
            .Select(date => new AccrualRulesChange(date, AccrualOn(values, date)))
            .ToList();

        return AccrualOn(values, DateOnly.MinValue) with { Changes = changes };
    }

    public static HolidayRequestRules Requests(IReadOnlyList<RuleValue> values, DateOnly date) =>
        new((int)ValueOn(values, RuleKey.MainHolidayNoticeMonths, date),
            (int)ValueOn(values, RuleKey.OtherHolidayNoticeMonths, date),
            (int)ValueOn(values, RuleKey.MainHolidayFirstMonth, date),
            (int)ValueOn(values, RuleKey.MainHolidayLastMonth, date),
            ValueOn(values, RuleKey.MaxHolidayDebtWeeks, date));

    public static IReadOnlyList<RuleError> Validate(RuleKey key, decimal value, DateOnly validFrom, DateOnly today)
    {
        var errors = new List<RuleError>();

        if (validFrom <= today)
            errors.Add(RuleError.ValidFromNotInFuture);

        if (!Limits.TryGetValue(key, out var limit)
            || value < limit.Min || value > limit.Max
            || (limit.Whole && value != Math.Truncate(value)))
            errors.Add(RuleError.ValueOutOfRange);

        return errors;
    }

    private static AccrualRules AccrualOn(IReadOnlyList<RuleValue> values, DateOnly date) =>
        new(ValueOn(values, RuleKey.FullTimeWeeklyHours, date),
            ValueOn(values, RuleKey.Weeks1to5HoursPerYear, date),
            ValueOn(values, RuleKey.Week6HoursPerYear, date));
}