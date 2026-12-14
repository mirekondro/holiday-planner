using LinqToDB.Mapping;

namespace BE.Infrastructure.Entities;

[Table("rule_parameter")]
public class RuleParameterEntity
{
    [Column("id"), PrimaryKey] public Guid Id { get; set; }
    [Column("name"), NotNull] public string Name { get; set; } = "";
    [Column("value"), NotNull] public decimal Value { get; set; }
    [Column("valid_from"), NotNull] public DateOnly ValidFrom { get; set; }
    [Column("created_by")] public Guid? CreatedBy { get; set; }
    [Column("created_at"), NotNull] public DateTimeOffset CreatedAt { get; set; }
}