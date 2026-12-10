using BE.Domain.Holiday;

namespace BE.Domain.Tests.Holiday;

public class EmployerCancellationRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 10);
    private static readonly DateOnly NextMonth = new(2027, 1, 11);
    private const string Reason = "Key project deadline moved, everyone is needed.";

    private static IReadOnlyList<EmployerCancellationError> Validate(
        bool approved = true, bool cancelled = false, HolidayAccount account = HolidayAccount.Weeks1to5,
        DateOnly? start = null, string? reason = Reason, bool forceMajeure = false) =>
        EmployerCancellationRules.Validate(approved, cancelled, account, start ?? NextMonth, Today, reason, forceMajeure);

    [Fact]
    public void FutureApprovedHolidayWithReason_CanBeCancelled() => Assert.Empty(Validate());

    [Fact]
    public void HolidayStartingToday_CannotBeCancelled() =>
        Assert.Contains(EmployerCancellationError.AlreadyStarted, Validate(start: Today));

    [Fact]
    public void HolidayInProgress_CannotBeCancelled() =>
        Assert.Contains(EmployerCancellationError.AlreadyStarted, Validate(start: Today.AddDays(-2)));

    [Fact]
    public void HolidayStartingTomorrow_CanBeCancelled() => Assert.Empty(Validate(start: Today.AddDays(1)));

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("busy")]
    public void MissingOrTooShortReason_IsRejected(string? reason) =>
        Assert.Contains(EmployerCancellationError.ReasonRequired, Validate(reason: reason));

    [Fact]
    public void Week6_NeedsForceMajeure()
    {
        Assert.Contains(EmployerCancellationError.Week6NeedsForceMajeure, Validate(account: HolidayAccount.Week6));
        Assert.Empty(Validate(account: HolidayAccount.Week6, forceMajeure: true));
    }

    [Fact]
    public void NotApprovedOrAlreadyCancelled_IsRejected()
    {
        Assert.Contains(EmployerCancellationError.NotAnApprovedHoliday, Validate(approved: false));
        Assert.Contains(EmployerCancellationError.AlreadyCancelled, Validate(cancelled: true));
    }
}
