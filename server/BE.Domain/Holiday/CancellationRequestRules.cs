namespace BE.Domain.Holiday;

public enum CancellationRequestError
{
    NotAnApprovedHoliday,
    AlreadyStarted,
    AlreadyCancelled,
    AlreadyRequested,
}

public static class CancellationRequestRules
{
    public static IReadOnlyList<CancellationRequestError> Validate(bool isApprovedHoliday, bool alreadyCancelled,
        bool cancellationPending, DateOnly holidayStart, DateOnly today)
    {
        var errors = new List<CancellationRequestError>();

        if (!isApprovedHoliday)
            errors.Add(CancellationRequestError.NotAnApprovedHoliday);
        if (alreadyCancelled)
            errors.Add(CancellationRequestError.AlreadyCancelled);
        if (cancellationPending)
            errors.Add(CancellationRequestError.AlreadyRequested);
        if (today >= holidayStart)
            errors.Add(CancellationRequestError.AlreadyStarted);

        return errors;
    }
}