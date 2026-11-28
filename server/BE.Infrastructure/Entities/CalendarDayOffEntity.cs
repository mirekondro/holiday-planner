using LinqToDB.Mapping;

namespace BE.Infrastructure.Entities;

[Table("calendar_day_off")]
public class CalendarDayOffEntity
{
    [Column("id"), PrimaryKey] public Guid Id { get; set; }
    [Column("day"), NotNull] public DateOnly Day { get; set; }
    [Column("name"), NotNull] public string Name { get; set; } = "";
    [Column("type"), NotNull] public string Type { get; set; } = "";
}
