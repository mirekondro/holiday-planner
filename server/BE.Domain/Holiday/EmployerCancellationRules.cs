namespace BE.Domain.Holiday;

public enum EmployerCancellationError
{
    /// <summary>Only an approved holiday request can be cancelled by the employer.</summary>
    NotAnApprovedHoliday,

    /// <summary>The holiday has already been cancelled.</summary>
    AlreadyCancelled,

    /// <summary>The holiday has started – the employer can never interrupt a holiday that has begun (KL 05.11 § 10).</summary>
    AlreadyStarted,

    /// <summary>A reason must be recorded.</summary>
    ReasonRequired,

    /// <summary>A planned 6th-week holiday may only be moved in force-majeure-like situations.</summary>
    Week6NeedsForceMajeure,
}

/// <summary>When may the employer take back approved holiday? Pure, so every rule is unit tested.</summary>
public static class EmployerCancellationRules
{
    public const int MinReasonLength = 10;

    public static IReadOnlyList<EmployerCancellationError> Validate(
        bool isApprovedHoliday, bool alreadyCancelled, HolidayAccount account, DateOnly holidayStart,
        DateOnly today, string? reason, bool forceMajeure)
    {
        var errors = new List<EmployerCancellationError>();

        if (!isApprovedHoliday) errors.Add(EmployerCancellationError.NotAnApprovedHoliday);
        if (alreadyCancelled) errors.Add(EmployerCancellationError.AlreadyCancelled);
        if (today >= holidayStart) errors.Add(EmployerCancellationError.AlreadyStarted);
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < MinReasonLength)
            errors.Add(EmployerCancellationError.ReasonRequired);
        if (account == HolidayAccount.Week6 && !forceMajeure)
            errors.Add(EmployerCancellationError.Week6NeedsForceMajeure);

        return errors;
    }
}
