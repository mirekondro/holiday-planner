namespace BE.Domain.Employees;

public record Employment(DateOnly Start, DateOnly? End, IReadOnlyList<WorkSchedule> Schedules)
{
    public bool IsEmployedOn(DateOnly date) => date >= Start && (End is null || date <= End);

    public WorkSchedule? ScheduleOn(DateOnly date) => Schedules.FirstOrDefault(s => s.AppliesOn(date));
}
