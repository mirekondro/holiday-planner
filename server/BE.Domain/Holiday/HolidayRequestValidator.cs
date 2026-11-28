using BE.Domain.Employees;

namespace BE.Domain.Holiday;

public static class HolidayRequestValidator
{
    public static HolidayRequestValidation Validate(HolidayRequest request, Employment employment,
        IReadOnlyList<LedgerEntry> entries, IReadOnlySet<DateOnly> daysOff,
        AccrualRules accrualRules, HolidayRequestRules requestRules)
    {
        if (request.From > request.To)
            return new HolidayRequestValidation([HolidayRequestError.EndBeforeStart], null);

        var cost = HolidayCostCalculator.Calculate(employment, request.From, request.To, daysOff);

        if (cost.TotalHours == 0m)
            return new HolidayRequestValidation([HolidayRequestError.NoWorkingDays], cost);

        var errors = new List<HolidayRequestError>();

        if (!HasEnoughNotice(request, requestRules))
            errors.Add(HolidayRequestError.TooShortNotice);

        if (request.IsMainHoliday && !IsInMainHolidayWindow(request, requestRules))
            errors.Add(HolidayRequestError.MainHolidayOutsideWindow);

        if (request.Account == HolidayAccount.Week6)
            errors.AddRange(CheckWeek6Balance(request, employment, entries, cost.TotalHours, accrualRules));
        else
            errors.AddRange(CheckWeeks1to5Balance(request, employment, entries, cost.TotalHours, accrualRules, requestRules));

        return new HolidayRequestValidation(errors, cost);
    }

    private static bool HasEnoughNotice(HolidayRequest request, HolidayRequestRules rules)
    {
        if (request.Account == HolidayAccount.Week6)
            return true;

        var months = request.IsMainHoliday ? rules.MainHolidayNoticeMonths : rules.OtherHolidayNoticeMonths;
        return request.From >= request.RequestedOn.AddMonths(months);
    }

    private static bool IsInMainHolidayWindow(HolidayRequest request, HolidayRequestRules rules) =>
        request.From.Year == request.To.Year
        && request.From.Month >= rules.MainHolidayFirstMonth
        && request.To.Month <= rules.MainHolidayLastMonth;

    private static IEnumerable<HolidayRequestError> CheckWeek6Balance(HolidayRequest request, Employment employment,
        IReadOnlyList<LedgerEntry> entries, decimal cost, AccrualRules rules)
    {
        var available = HolidayBalance.Available(employment, HolidayAccount.Week6, request.From, entries, rules);

        if (available < cost)
            yield return HolidayRequestError.InsufficientBalance;
    }

    private static IEnumerable<HolidayRequestError> CheckWeeks1to5Balance(HolidayRequest request, Employment employment,
        IReadOnlyList<LedgerEntry> entries, decimal cost, AccrualRules accrualRules, HolidayRequestRules requestRules)
    {
        const HolidayAccount account = HolidayAccount.Weeks1to5;
        var currentYear = HolidayYear.EarningYearFor(account, request.From);

        var olderAvailable = HolidayBalance.UsableEarningYears(account, request.From)
            .Where(year => year < currentYear)
            .Sum(year => HolidayBalance.InEarningYear(employment, account, year, request.From, entries, accrualRules));

        var fromCurrentYear = cost - Math.Clamp(olderAvailable, 0m, cost);

        var currentNow = HolidayBalance.InEarningYear(employment, account, currentYear, request.From, entries, accrualRules);
        var weekHours = employment.ScheduleOn(request.From)?.WeeklyHours ?? accrualRules.FullTimeWeeklyHours;
        var maxDebt = weekHours * requestRules.MaxDebtWeeks;

        if (currentNow - fromCurrentYear < -maxDebt)
            yield return HolidayRequestError.ExceedsHolidayDebt;

        var afterEarningYear = HolidayYear.EarningEnd(account, currentYear).AddDays(1);
        var currentAtYearEnd = HolidayBalance.InEarningYear(employment, account, currentYear, afterEarningYear, entries, accrualRules);

        if (currentAtYearEnd - fromCurrentYear < 0m)
            yield return HolidayRequestError.NegativeOnAugust31;
    }
}