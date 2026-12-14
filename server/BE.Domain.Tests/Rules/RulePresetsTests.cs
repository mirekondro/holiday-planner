using BE.Domain.Rules;

namespace BE.Domain.Tests.Rules;

public class RulePresetsTests
{
    private static readonly DateOnly Today = new(2026, 12, 13);
    private static readonly DateOnly From = new(2027, 1, 1);

    private static RuleValue[] Applied(string presetId, DateOnly validFrom) =>
        RulePresets.Find(presetId)!.Values.Select(v => new RuleValue(v.Key, v.Value, validFrom)).ToArray();

    [Fact]
    public void WithoutStoredValues_TheBusinessEsbjergPresetApplies()
    {
        Assert.Equal(RulePresets.BusinessEsbjerg, RulePresets.Matching([], Today));
    }

    [Fact]
    public void AppliedPreset_IsCurrentFromItsDateOnly()
    {
        var values = Applied(RulePresets.FerielovenMinimum, From);

        Assert.Equal(RulePresets.BusinessEsbjerg, RulePresets.Matching(values, From.AddDays(-1)));
        Assert.Equal(RulePresets.FerielovenMinimum, RulePresets.Matching(values, From));
    }

    [Fact]
    public void ChangingOneValueAfterwards_MakesItACustomRuleSet()
    {
        RuleValue[] values = [new(RuleKey.Week6HoursPerYear, 20m, From)];

        Assert.Null(RulePresets.Matching(values, From));
    }

    [Fact]
    public void EveryPreset_HasAValidValueForEveryRule()
    {
        foreach (var preset in RulePresets.All)
        foreach (var key in Enum.GetValues<RuleKey>())
        {
            Assert.True(preset.Values.ContainsKey(key), $"{preset.Id} has no value for {key}");
            Assert.Empty(RuleBook.Validate(key, preset.Values[key], Today.AddDays(1), Today));
        }
    }

    [Fact]
    public void UnknownPreset_IsNotFound()
    {
        Assert.Null(RulePresets.Find("does-not-exist"));
    }
}
