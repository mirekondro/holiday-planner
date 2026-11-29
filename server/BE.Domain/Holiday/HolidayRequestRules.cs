namespace BE.Domain.Holiday;

public record HolidayRequestRules(
    int MainHolidayNoticeMonths,
    int OtherHolidayNoticeMonths,
    int MainHolidayFirstMonth,
    int MainHolidayLastMonth,
    decimal MaxDebtWeeks)
{
    public static HolidayRequestRules BusinessEsbjerg { get; } = new(3, 1, 5, 9, 1m);
}