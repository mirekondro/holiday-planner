using BE.Domain.Employees;
using BE.Domain.Holiday;

namespace BE.Domain.Tests.Holiday;

public class HolidayConsumptionTests
{
    private static readonly IReadOnlyList<LedgerEntry> NoEntries = [];

    private static Employment Anna() =>
        new(new DateOnly(2026, 9, 1), null, [WorkSchedule.FullTime(new DateOnly(2026, 9, 1))]);

    private static LedgerEntry Used(int earningYear, decimal hours) =>
        new(Guid.Empty, HolidayAccount.Weeks1to5, earningYear, new DateOnly(2027, 1, 1), LedgerEntryType.Usage, -hours);

    private static IReadOnlyList<HolidayAllocation> Allocate(HolidayAccount account, DateOnly date, decimal hours,
                                                             Employment employment, IReadOnlyList<LedgerEntry> entries) =>
        HolidayConsumption.Allocate(employment, account, date, hours, entries, AccrualRules.BusinessEsbjerg);

    [Fact]
    public void OnlyOneEarningYearUsable_TakesEverythingFromIt()
    {
        var result = Allocate(HolidayAccount.Weeks1to5, new DateOnly(2027, 2, 1), 37m, Anna(), NoEntries);

        Assert.Equal(new[] { new HolidayAllocation(2026, 37m) }, result);
    }

    [Fact]
    public void InAutumn_OlderEarningYearIsUsedFirst()
    {
        var result = Allocate(HolidayAccount.Weeks1to5, new DateOnly(2027, 10, 4), 74m, Anna(), [Used(2026, 100m)]);

        Assert.Equal(new[] { new HolidayAllocation(2026, 74m) }, result);
    }

    [Fact]
    public void InAutumn_WhenOlderYearRunsOut_TheRestComesFromTheNewYear()
    {
        var result = Allocate(HolidayAccount.Weeks1to5, new DateOnly(2027, 10, 4), 74m, Anna(), [Used(2026, 180m)]);

        Assert.Equal(new[] { new HolidayAllocation(2026, 5m), new HolidayAllocation(2027, 69m) }, result);
    }

    [Fact]
    public void Week6_UsesTheEarningYearThatIsUsableOnThatDate()
    {
        var employment = new Employment(new DateOnly(2026, 1, 1), null, [WorkSchedule.FullTime(new DateOnly(2026, 1, 1))]);

        var result = Allocate(HolidayAccount.Week6, new DateOnly(2027, 6, 1), 7.5m, employment, NoEntries);

        Assert.Equal(new[] { new HolidayAllocation(2026, 7.5m) }, result);
    }
}