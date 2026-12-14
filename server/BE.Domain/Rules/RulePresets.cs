namespace BE.Domain.Rules;

public record RulePreset(string Id, string Name, IReadOnlyDictionary<RuleKey, decimal> Values);

public static class RulePresets
{
    public const string BusinessEsbjerg = "kl-05-11";
    public const string FerielovenMinimum = "ferieloven-minimum";

    public static IReadOnlyList<RulePreset> All { get; } =
    [
        new(BusinessEsbjerg, "Ferieloven + 6th holiday week (KL 05.11, Business Esbjerg)", RuleBook.Defaults),
        new(FerielovenMinimum, "Ferieloven minimum (5 weeks)", With(RuleBook.Defaults, RuleKey.Week6HoursPerYear, 0m)),
    ];

    public static RulePreset? Find(string id) => All.FirstOrDefault(p => p.Id == id);

    public static string? Matching(IReadOnlyList<RuleValue> values, DateOnly date) =>
        All.FirstOrDefault(p => p.Values.All(v => RuleBook.ValueOn(values, v.Key, date) == v.Value))?.Id;

    private static Dictionary<RuleKey, decimal> With(IReadOnlyDictionary<RuleKey, decimal> source, RuleKey key, decimal value)
    {
        var copy = source.ToDictionary();
        copy[key] = value;
        return copy;
    }
}
