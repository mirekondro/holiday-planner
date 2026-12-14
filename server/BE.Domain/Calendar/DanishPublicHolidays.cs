namespace BE.Domain.Calendar;

public record DayOff(DateOnly Day, string Name, DayOffType Type);

/// <summary>
/// The Danish public holidays (helligdage) for a year. Most of them move with Easter.
/// Store bededag is no longer a public holiday from 2024. Grundlovsdag (5 June) is not a public holiday by law.
/// </summary>
public static class DanishPublicHolidays
{
    public static IReadOnlyList<DayOff> For(int year)
    {
        var easter = EasterSunday(year);
        DayOff Holiday(DateOnly day, string name) => new(day, name, DayOffType.PublicHoliday);

        var holidays = new List<DayOff>
        {
            Holiday(new DateOnly(year, 1, 1), "Nytårsdag"),
            Holiday(easter.AddDays(-3), "Skærtorsdag"),
            Holiday(easter.AddDays(-2), "Langfredag"),
            Holiday(easter, "Påskedag"),
            Holiday(easter.AddDays(1), "2. påskedag"),
        };
        if (year < 2024)
            holidays.Add(Holiday(easter.AddDays(26), "Store bededag"));
        holidays.AddRange(
        [
            Holiday(easter.AddDays(39), "Kristi himmelfartsdag"),
            Holiday(easter.AddDays(49), "Pinsedag"),
            Holiday(easter.AddDays(50), "2. pinsedag"),
            Holiday(new DateOnly(year, 12, 25), "Juledag"),
            Holiday(new DateOnly(year, 12, 26), "2. juledag"),
        ]);
        return holidays;
    }

    /// <summary>Business Esbjerg's company days off: Christmas Eve and New Year's Eve.</summary>
    public static IReadOnlyList<DayOff> BusinessEsbjergCompanyDays(int year) =>
    [
        new(new DateOnly(year, 12, 24), "Juleaftensdag", DayOffType.CompanyDayOff),
        new(new DateOnly(year, 12, 31), "Nytårsaftensdag", DayOffType.CompanyDayOff),
    ];

    /// <summary>Easter Sunday in the Gregorian calendar (the "anonymous Gregorian" / Meeus algorithm).</summary>
    public static DateOnly EasterSunday(int year)
    {
        var a = year % 19;
        var b = year / 100;
        var c = year % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = (19 * a + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + 2 * e + 2 * i - h - k) % 7;
        var m = (a + 11 * h + 22 * l) / 451;
        var month = (h + l - 7 * m + 114) / 31;
        var day = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(year, month, day);
    }
}
