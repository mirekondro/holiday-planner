using BE.Domain.Employees;

namespace BE.Domain.Holiday;

public enum SettlementKind
{
    HolidayFund,
    Payout,
}

public enum SettlementReason
{
    Expired,
    Leaving,
}

public record SettlementItem(HolidayAccount Account, int EarningYear, SettlementKind Kind, SettlementReason Reason, decimal Hours);

public static class Settlement
{
    private static readonly HolidayAccount[] Accounts = [HolidayAccount.Weeks1to5, HolidayAccount.Week6];

    public static IReadOnlyList<SettlementItem> For(Employment employment, DateOnly date,
        IReadOnlyList<LedgerEntry> entries, AccrualRules rules)
    {
        var left = employment.End is { } end && end < date;
        var items = new List<SettlementItem>();

        foreach (var account in Accounts)
        {
            var current = HolidayYear.EarningYearFor(account, date);

            for (var year = current - 3; year <= current; year++)
            {
                if (HolidayYear.EarningStart(account, year) > date)
                    continue;

                var expired = HolidayYear.UsageEnd(account, year) < date;
                if (!expired && !left)
                    continue;

                var balance = HolidayBalance.InEarningYear(employment, account, year, date, entries, rules);
                if (balance <= 0m)
                    continue;

                if (left)
                {
                    items.Add(new SettlementItem(account, year, SettlementKind.Payout, SettlementReason.Leaving, balance));
                    continue;
                }

                if (account == HolidayAccount.Week6)
                {
                    items.Add(new SettlementItem(account, year, SettlementKind.Payout, SettlementReason.Expired, balance));
                    continue;
                }

                var fifthWeek = Math.Round(Accrual.Accrued(employment, account, year, date, rules) / 5m, 2,
                    MidpointRounding.AwayFromZero);
                var payout = Math.Min(balance, fifthWeek);
                var fund = balance - payout;

                if (payout > 0m)
                    items.Add(new SettlementItem(account, year, SettlementKind.Payout, SettlementReason.Expired, payout));
                if (fund > 0m)
                    items.Add(new SettlementItem(account, year, SettlementKind.HolidayFund, SettlementReason.Expired, fund));
            }
        }

        return items;
    }
}
