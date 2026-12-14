using BE.Domain.Holiday;

namespace BE.Domain.Tests.Holiday;

public class TransferRulesTests
{
    [Fact]
    public void UpToOneWeekOfTheBalance_CanBeTransferred() =>
        Assert.Empty(TransferRules.Validate(37m, 37m, 0m, 100m));

    [Fact]
    public void MoreThanOneWeek_IsRejected() =>
        Assert.Equal([TransferError.MoreThanOneWeek], TransferRules.Validate(38m, 37m, 0m, 100m));

    [Fact]
    public void EarlierTransfersOfTheSameYear_CountTowardsTheWeek() =>
        Assert.Equal([TransferError.MoreThanOneWeek], TransferRules.Validate(10m, 37m, 30m, 100m));

    [Fact]
    public void MoreThanTheBalance_IsRejected() =>
        Assert.Equal([TransferError.MoreThanBalance], TransferRules.Validate(20m, 37m, 0m, 15m));

    [Fact]
    public void ZeroHours_IsRejected() =>
        Assert.Equal([TransferError.NotPositive], TransferRules.Validate(0m, 37m, 0m, 100m));

    [Fact]
    public void PartTime_OneWeekIsTheirOwnWeek() =>
        Assert.Equal([TransferError.MoreThanOneWeek], TransferRules.Validate(25m, 20m, 0m, 100m));

    [Fact]
    public void SourceYear_IsTheOldestYearThatCanStillBeUsed()
    {
        Assert.Equal(2025, TransferRules.SourceEarningYear(HolidayAccount.Weeks1to5, new DateOnly(2026, 12, 14)));
        Assert.Equal(2026, TransferRules.SourceEarningYear(HolidayAccount.Weeks1to5, new DateOnly(2027, 1, 4)));
    }
}
