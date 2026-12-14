namespace BE.Domain.Holiday;

public record HolidayCostDay(DateOnly Date, decimal Hours);

public record HolidayCost(IReadOnlyList<HolidayCostDay> Days)
{
    public decimal TotalHours => Days.Sum(d => d.Hours);
}