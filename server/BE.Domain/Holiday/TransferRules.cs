namespace BE.Domain.Holiday;

public enum TransferError
{
    NothingToTransfer,
    NotPositive,
    MoreThanOneWeek,
    MoreThanBalance,
}

public static class TransferRules
{
    public const decimal MaxWeeks = 1m;

    public static int? SourceEarningYear(HolidayAccount account, DateOnly date) =>
        HolidayBalance.UsableEarningYears(account, date) is { Count: > 0 } years ? years[0] : null;

    public static IReadOnlyList<TransferError> Validate(decimal hours, decimal weeklyHours, decimal alreadyTransferred,
        decimal sourceBalance)
    {
        var errors = new List<TransferError>();

        if (weeklyHours <= 0m || sourceBalance <= 0m)
            errors.Add(TransferError.NothingToTransfer);
        if (hours <= 0m)
            errors.Add(TransferError.NotPositive);
        if (hours + alreadyTransferred > weeklyHours * MaxWeeks)
            errors.Add(TransferError.MoreThanOneWeek);
        if (hours > sourceBalance)
            errors.Add(TransferError.MoreThanBalance);

        return errors;
    }
}
