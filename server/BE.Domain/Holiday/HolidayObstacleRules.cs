namespace BE.Domain.Holiday;

/// <summary>When did the illness start compared to the holiday? Decided from the dates, not chosen by the user.</summary>
public enum HolidayObstacleKind
{
    /// <summary>Ill when the holiday should begin – the employee does not have to start it (Ferieloven § 12).</summary>
    IllBeforeStart,

    /// <summary>Fell ill after the holiday began – replacement holiday after 5 sick days per holiday year (§ 13).</summary>
    IllDuring,
}

public enum HolidayObstacleError
{
    /// <summary>Only an approved holiday request can be interrupted by illness.</summary>
    NotAnApprovedHoliday,

    /// <summary>The holiday was cancelled, its hours are already back.</summary>
    HolidayCancelled,

    /// <summary>Illness is registered from the first holiday day – until then the employee may still recover.</summary>
    HolidayNotStarted,

    /// <summary>The sick period ends before it starts.</summary>
    SickPeriodInvalid,

    /// <summary>The illness cannot start in the future.</summary>
    SickInFuture,

    /// <summary>The sick period does not touch the holiday.</summary>
    OutsideHoliday,

    /// <summary>Illness during the holiday needs medical documentation (paid by the employee).</summary>
    DocumentationRequired,

    /// <summary>The 6th week is not covered by the Holiday Act; it is only suspended in special cases.</summary>
    Week6NeedsSpecialCase,

    /// <summary>Part of this sick period is already registered for the holiday.</summary>
    OverlapsRegisteredIllness,
}

public record SickPeriod(DateOnly From, DateOnly To)
{
    public bool Overlaps(SickPeriod other) => From <= other.To && other.From <= To;
}

/// <summary>Everything the rules need to know about one illness registration.</summary>
public record HolidayObstacleCase(
    bool IsApprovedHoliday,
    bool IsCancelled,
    HolidayAccount Account,
    DateOnly HolidayStart,
    DateOnly HolidayEnd,
    SickPeriod Sick,
    bool DocumentationReceived,
    bool Week6SpecialCase);

/// <summary>One holiday working day the employee was ill. Replaced = the hours go back to the balance.</summary>
public record ObstacleDay(DateOnly Date, decimal Hours, bool Replaced);

/// <summary>
/// Illness before or during holiday (issue #38). Pure, so every rule is unit tested.
/// Simplification: the 5 waiting days are not reduced for employees who were not employed the whole holiday year.
/// </summary>
public static class HolidayObstacleRules
{
    /// <summary>The first 5 sick holiday days in a holiday year are not replaced (Ferieloven § 13, stk. 3).</summary>
    public const int WaitingDaysPerHolidayYear = 5;

    /// <summary>The holiday year (ferieår) runs 1 September – 31 August; it is named by the year it starts in.</summary>
    public static int HolidayYearOf(DateOnly date) => date.Month >= 9 ? date.Year : date.Year - 1;

    public static HolidayObstacleKind KindOf(DateOnly holidayStart, DateOnly sickFrom) =>
        sickFrom <= holidayStart ? HolidayObstacleKind.IllBeforeStart : HolidayObstacleKind.IllDuring;

    public static IReadOnlyList<HolidayObstacleError> Validate(
        HolidayObstacleCase c, IReadOnlyList<SickPeriod> registered, DateOnly today)
    {
        var errors = new List<HolidayObstacleError>();

        if (!c.IsApprovedHoliday) errors.Add(HolidayObstacleError.NotAnApprovedHoliday);
        if (c.IsCancelled) errors.Add(HolidayObstacleError.HolidayCancelled);
        if (today < c.HolidayStart) errors.Add(HolidayObstacleError.HolidayNotStarted);

        if (c.Sick.From > c.Sick.To)
        {
            errors.Add(HolidayObstacleError.SickPeriodInvalid);
            return errors; // the other date rules make no sense for a reversed period
        }

        if (c.Sick.From > today) errors.Add(HolidayObstacleError.SickInFuture);
        if (c.Sick.To < c.HolidayStart || c.Sick.From > c.HolidayEnd) errors.Add(HolidayObstacleError.OutsideHoliday);

        if (KindOf(c.HolidayStart, c.Sick.From) == HolidayObstacleKind.IllDuring && !c.DocumentationReceived)
            errors.Add(HolidayObstacleError.DocumentationRequired);

        if (c.Account == HolidayAccount.Week6 && !c.Week6SpecialCase)
            errors.Add(HolidayObstacleError.Week6NeedsSpecialCase);

        if (registered.Any(r => r.Overlaps(c.Sick)))
            errors.Add(HolidayObstacleError.OverlapsRegisteredIllness);

        return errors;
    }

    /// <summary>
    /// Which sick holiday days are replaced. <paramref name="sickHolidayDays"/> are the holiday days inside the sick period
    /// with the hours they cost; days without hours (weekends, public holidays) are not holiday and are skipped.
    /// <paramref name="waitingDaysUsed"/> = waiting days already counted, per holiday year.
    /// </summary>
    public static IReadOnlyList<ObstacleDay> Calculate(HolidayObstacleKind kind, HolidayAccount account,
        IEnumerable<HolidayCostDay> sickHolidayDays, IReadOnlyDictionary<int, int> waitingDaysUsed)
    {
        // Waiting days only apply to illness that starts during weeks 1–5. Ill before the start: nothing was taken.
        // 6th week in a special case: suspended as a whole.
        var hasWaitingDays = kind == HolidayObstacleKind.IllDuring && account == HolidayAccount.Weeks1to5;
        var used = new Dictionary<int, int>(waitingDaysUsed);
        var result = new List<ObstacleDay>();

        foreach (var day in sickHolidayDays.Where(d => d.Hours > 0m).OrderBy(d => d.Date))
        {
            var year = HolidayYearOf(day.Date);
            var usedInYear = used.GetValueOrDefault(year);

            if (hasWaitingDays && usedInYear < WaitingDaysPerHolidayYear)
            {
                used[year] = usedInYear + 1;
                result.Add(new ObstacleDay(day.Date, day.Hours, Replaced: false));
            }
            else
            {
                result.Add(new ObstacleDay(day.Date, day.Hours, Replaced: true));
            }
        }

        return result;
    }

    /// <summary>
    /// Splits the returned hours over the earning years the holiday used (<paramref name="stillUsed"/> = hours of each
    /// earning year that have not been returned yet). Newest year first – it stays valid longest for the replacement
    /// holiday. Never returns more than the holiday used.
    /// </summary>
    public static IReadOnlyList<HolidayAllocation> SplitReturn(decimal hours, IReadOnlyList<HolidayAllocation> stillUsed)
    {
        var result = new List<HolidayAllocation>();
        var remaining = hours;

        foreach (var year in stillUsed.Where(u => u.Hours > 0m).OrderByDescending(u => u.EarningYear))
        {
            if (remaining <= 0m) break;
            var back = Math.Min(remaining, year.Hours);
            result.Add(new HolidayAllocation(year.EarningYear, back));
            remaining -= back;
        }

        return result;
    }
}
