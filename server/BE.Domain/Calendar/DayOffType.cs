namespace BE.Domain.Calendar;

public enum DayOffType
{
    /// <summary>Danish public holiday (helligdag), e.g. Juledag.</summary>
    PublicHoliday,

    /// <summary>Extra day off decided by the company, e.g. 24 and 31 December at Business Esbjerg.</summary>
    CompanyDayOff,
}
