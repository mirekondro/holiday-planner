using System.ComponentModel.DataAnnotations;
using BE.Domain.Rules;

namespace BE.Api.Contracts;

public record RuleChangeDto(Guid Id, decimal Value, DateOnly ValidFrom);

public record RuleDto(RuleKey Key, decimal CurrentValue, decimal DefaultValue, List<RuleChangeDto> Changes);

public record AddRuleValueRequest([Required] RuleKey? Key, [Required] decimal? Value, [Required] DateOnly? ValidFrom);

public record RulePresetValueDto(RuleKey Key, decimal Value);

public record RulePresetDto(string Id, string Name, List<RulePresetValueDto> Values);

public record RulePresetsDto(string? CurrentPresetId, List<RulePresetDto> Presets);

public record ApplyPresetRequest([Required] DateOnly? ValidFrom);
