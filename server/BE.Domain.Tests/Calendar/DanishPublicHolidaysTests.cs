using BE.Domain.Calendar;

namespace BE.Domain.Tests.Calendar;

public class DanishPublicHolidaysTests
{
    [Theory]
    [InlineData(2024, 3, 31)]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 5)]
    [InlineData(2027, 3, 28)]
    [InlineData(2028, 4, 16)]
    public void EasterSunday_IsCorrect(int year, int month, int day) =>
        Assert.Equal(new DateOnly(year, month, day), DanishPublicHolidays.EasterSunday(year));

    [Fact]
    public void For2026_HasTheTenPublicHolidays()
    {
        var days = DanishPublicHolidays.For(2026).ToDictionary(d => d.Name, d => d.Day);

        Assert.Equal(10, days.Count);
        Assert.Equal(new DateOnly(2026, 1, 1), days["Nytårsdag"]);
        Assert.Equal(new DateOnly(2026, 4, 2), days["Skærtorsdag"]);
        Assert.Equal(new DateOnly(2026, 4, 3), days["Langfredag"]);
        Assert.Equal(new DateOnly(2026, 4, 6), days["2. påskedag"]);
        Assert.Equal(new DateOnly(2026, 5, 14), days["Kristi himmelfartsdag"]);
        Assert.Equal(new DateOnly(2026, 5, 25), days["2. pinsedag"]);
        Assert.Equal(new DateOnly(2026, 12, 26), days["2. juledag"]);
    }

    [Fact]
    public void StoreBededag_OnlyBefore2024()
    {
        Assert.Contains(DanishPublicHolidays.For(2023), d => d.Name == "Store bededag" && d.Day == new DateOnly(2023, 5, 5));
        Assert.DoesNotContain(DanishPublicHolidays.For(2024), d => d.Name == "Store bededag");
    }

    [Fact]
    public void AllAreUniqueDatesInTheYear()
    {
        var days = DanishPublicHolidays.For(2027);

        Assert.All(days, d => Assert.Equal(2027, d.Day.Year));
        Assert.Equal(days.Count, days.Select(d => d.Day).Distinct().Count());
        Assert.All(days, d => Assert.Equal(DayOffType.PublicHoliday, d.Type));
    }

    [Fact]
    public void CompanyDays_AreChristmasEveAndNewYearsEve() =>
        Assert.Equal(
            [new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 31)],
            DanishPublicHolidays.BusinessEsbjergCompanyDays(2026).Select(d => d.Day));
}
