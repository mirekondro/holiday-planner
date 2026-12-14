using LinqToDB.Mapping;

namespace BE.Infrastructure.Entities;

[Table("request")]
public class RequestEntity
{
    [Column("id"), PrimaryKey] public Guid Id { get; set; }
    [Column("employee_id"), NotNull] public Guid EmployeeId { get; set; }
    [Column("type"), NotNull] public string Type { get; set; } = "";
    [Column("account"), NotNull] public string Account { get; set; } = "";
    [Column("start_date")] public DateOnly? StartDate { get; set; }
    [Column("end_date")] public DateOnly? EndDate { get; set; }
    [Column("hours"), NotNull] public decimal Hours { get; set; }
    [Column("is_main_holiday"), NotNull] public bool IsMainHoliday { get; set; }
    [Column("earning_year")] public int? EarningYear { get; set; }
    [Column("related_request_id")] public Guid? RelatedRequestId { get; set; }
    [Column("status"), NotNull] public string Status { get; set; } = "";
    [Column("created_at"), NotNull] public DateTimeOffset CreatedAt { get; set; }
    [Column("decided_by")] public Guid? DecidedBy { get; set; }
    [Column("decided_at")] public DateTimeOffset? DecidedAt { get; set; }
    [Column("comment")] public string? Comment { get; set; }

    /// <summary>True for a cancellation the employer (accountant) made, see 0007_employer_cancellation.sql.</summary>
    [Column("initiated_by_employer"), NotNull] public bool InitiatedByEmployer { get; set; }

    /// <summary>The employee's financial loss the employer has to cover (described, not an amount – money is payroll's job).</summary>
    [Column("loss_note")] public string? LossNote { get; set; }
}