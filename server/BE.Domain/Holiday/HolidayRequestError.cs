namespace BE.Domain.Holiday;

public enum HolidayRequestError
{
    EndBeforeStart,
    NoWorkingDays,
    TooShortNotice,
    MainHolidayOutsideWindow,
    InsufficientBalance,
    ExceedsHolidayDebt,
    NegativeOnAugust31
}