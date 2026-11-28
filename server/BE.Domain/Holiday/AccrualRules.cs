namespace BE.Domain.Holiday;

public record AccrualRules(decimal FullTimeWeeklyHours, decimal Weeks1to5HoursPerYear, decimal Week6HoursPerYear)
{
    public static AccrualRules BusinessEsbjerg { get; } = new(37m, 185m, 37m);

    public decimal HoursPerYear(HolidayAccount account) => account switch
    {
        HolidayAccount.Weeks1to5 => Weeks1to5HoursPerYear,
        HolidayAccount.Week6 => Week6HoursPerYear,
        _ => throw new ArgumentOutOfRangeException(nameof(account))
    };
}
