using BE.Domain.Holiday;

namespace BE.Api.Contracts;

public record EarningYearBalanceDto(int EarningYear, DateOnly EarnedFrom, DateOnly EarnedTo, DateOnly UsableFrom,
    DateOnly ExpiresOn, decimal Accrued, decimal Ledger, decimal Balance);

public record AccountBalanceDto(HolidayAccount Account, decimal Available, decimal NotYetUsable, decimal Pending,
    List<EarningYearBalanceDto> EarningYears);

public record EmployeeBalanceDto(Guid EmployeeId, DateOnly On, decimal WeeklyHours, List<AccountBalanceDto> Accounts);

public record BalancePointDto(DateOnly Date, decimal Weeks1to5, decimal Week6);

public static class BalanceMapping
{
    public static AccountBalanceDto ToDto(AccountBalance balance, decimal pending) =>
        new(balance.Account, balance.Available, balance.NotYetUsable, pending,
            balance.EarningYears
                .Select(y => new EarningYearBalanceDto(y.EarningYear, y.EarnedFrom, y.EarnedTo, y.UsableFrom,
                    y.ExpiresOn, y.Accrued, y.Ledger, y.Balance))
                .ToList());

    public static BalancePointDto ToDto(BalancePoint point) => new(point.Date, point.Weeks1to5, point.Week6);
}