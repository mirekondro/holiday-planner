using LinqToDB.Mapping;

namespace BE.Infrastructure.Entities;

/// <summary>Illness before or during approved holiday, see 0008_holiday_obstacle.sql.</summary>
[Table("holiday_obstacle")]
public class HolidayObstacleEntity
{
    [Column("id"), PrimaryKey] public Guid Id { get; set; }
    [Column("employee_id"), NotNull] public Guid EmployeeId { get; set; }
    [Column("holiday_request_id"), NotNull] public Guid HolidayRequestId { get; set; }
    [Column("kind"), NotNull] public string Kind { get; set; } = "";
    [Column("sick_from"), NotNull] public DateOnly SickFrom { get; set; }
    [Column("sick_to"), NotNull] public DateOnly SickTo { get; set; }
    [Column("documentation_received"), NotNull] public bool DocumentationReceived { get; set; }
    [Column("week6_special_case"), NotNull] public bool Week6SpecialCase { get; set; }
    [Column("returned_hours"), NotNull] public decimal ReturnedHours { get; set; }
    [Column("note")] public string? Note { get; set; }
    [Column("registered_by")] public Guid? RegisteredBy { get; set; }
    [Column("created_at"), NotNull] public DateTimeOffset CreatedAt { get; set; }
}

[Table("holiday_obstacle_day")]
public class HolidayObstacleDayEntity
{
    [Column("obstacle_id"), PrimaryKey(0)] public Guid ObstacleId { get; set; }
    [Column("day"), PrimaryKey(1)] public DateOnly Day { get; set; }
    [Column("hours"), NotNull] public decimal Hours { get; set; }
    [Column("replaced"), NotNull] public bool Replaced { get; set; }
}
