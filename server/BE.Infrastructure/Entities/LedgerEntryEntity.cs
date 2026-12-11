using LinqToDB.Mapping;

namespace BE.Infrastructure.Entities;

[Table("ledger_entry")]
public class LedgerEntryEntity
{
    [Column("id"), PrimaryKey] public Guid Id { get; set; }
    [Column("employee_id"), NotNull] public Guid EmployeeId { get; set; }
    [Column("account"), NotNull] public string Account { get; set; } = "";
    [Column("earning_year"), NotNull] public int EarningYear { get; set; }
    [Column("entry_date"), NotNull] public DateOnly EntryDate { get; set; }
    [Column("type"), NotNull] public string Type { get; set; } = "";
    [Column("hours"), NotNull] public decimal Hours { get; set; }
    [Column("request_id")] public Guid? RequestId { get; set; }
    [Column("note")] public string? Note { get; set; }
    [Column("created_at"), NotNull] public DateTimeOffset CreatedAt { get; set; }

    /// <summary>The illness registration that created an 'ObstacleReturn' entry, see 0008_holiday_obstacle.sql.</summary>
    [Column("obstacle_id")] public Guid? ObstacleId { get; set; }
}