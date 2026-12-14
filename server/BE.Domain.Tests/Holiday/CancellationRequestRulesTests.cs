using BE.Domain.Holiday;

namespace BE.Domain.Tests.Holiday;

public class CancellationRequestRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);
    private static readonly DateOnly NextMonth = new(2027, 1, 18);

    [Fact]
    public void ApprovedHolidayInTheFuture_CanBeCancelled() =>
        Assert.Empty(CancellationRequestRules.Validate(true, false, false, NextMonth, Today));

    [Fact]
    public void HolidayThatStartsToday_HasAlreadyStarted() =>
        Assert.Equal([CancellationRequestError.AlreadyStarted],
            CancellationRequestRules.Validate(true, false, false, Today, Today));

    [Fact]
    public void PendingHoliday_IsWithdrawnInsteadOfCancelled() =>
        Assert.Equal([CancellationRequestError.NotAnApprovedHoliday],
            CancellationRequestRules.Validate(false, false, false, NextMonth, Today));

    [Fact]
    public void AlreadyCancelledHoliday_CannotBeCancelledAgain() =>
        Assert.Equal([CancellationRequestError.AlreadyCancelled],
            CancellationRequestRules.Validate(true, true, false, NextMonth, Today));

    [Fact]
    public void SecondRequestWhileTheFirstIsPending_IsRejected() =>
        Assert.Equal([CancellationRequestError.AlreadyRequested],
            CancellationRequestRules.Validate(true, false, true, NextMonth, Today));
}