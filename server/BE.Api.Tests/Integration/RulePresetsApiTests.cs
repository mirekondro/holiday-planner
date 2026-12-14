using System.Net;
using System.Net.Http.Json;

namespace BE.Api.Tests.Integration;

public record RulePresetValueJson(string Key, decimal Value);
public record RulePresetJson(string Id, string Name, List<RulePresetValueJson> Values);
public record RulePresetsJson(string? CurrentPresetId, List<RulePresetJson> Presets);

[Collection(ApiCollection.Name)]
public class RulePresetsApiTests(ApiFactory api)
{
    private const string Url = "/api/rules";

    private static string ApplyUrl(string presetId) => $"{Url}/presets/{presetId}/apply";

    private static async Task<RuleJson> Find(HttpClient client, string key) =>
        (await client.GetFromJsonAsync<List<RuleJson>>(Url, TestData.Json))!.Single(r => r.Key == key);

    [Fact]
    public async Task Presets_ListsBothWithBusinessEsbjergAsCurrent()
    {
        var presets = (await api.As("Employee").GetFromJsonAsync<RulePresetsJson>($"{Url}/presets", TestData.Json))!;

        Assert.Equal("kl-05-11", presets.CurrentPresetId);
        Assert.Equal(new[] { "kl-05-11", "ferieloven-minimum" }, presets.Presets.Select(p => p.Id));
        Assert.All(presets.Presets, p => Assert.Equal(8, p.Values.Count));
    }

    [Fact]
    public async Task Apply_AsOwner_StoresEveryValueFromTheDate()
    {
        var owner = api.As("SystemOwner");
        var from = new DateOnly(2099, 2, 1);

        var response = await owner.PostAsJsonAsync(ApplyUrl("ferieloven-minimum"), new { validFrom = from });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains((await Find(owner, "Week6HoursPerYear")).Changes, c => c.Value == 0m && c.ValidFrom == from);
        Assert.Contains((await Find(owner, "MainHolidayNoticeMonths")).Changes, c => c.Value == 3m && c.ValidFrom == from);
    }

    [Fact]
    public async Task Apply_TwiceOnTheSameDate_ReplacesTheValues()
    {
        var owner = api.As("SystemOwner");
        var from = new DateOnly(2099, 3, 1);

        await owner.PostAsJsonAsync(ApplyUrl("ferieloven-minimum"), new { validFrom = from });
        var second = await owner.PostAsJsonAsync(ApplyUrl("kl-05-11"), new { validFrom = from });

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var week6 = (await Find(owner, "Week6HoursPerYear")).Changes.Single(c => c.ValidFrom == from);
        Assert.Equal(37m, week6.Value);
    }

    [Fact]
    public async Task Apply_StartingToday_Is400()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        var response = await api.As("SystemOwner").PostAsJsonAsync(ApplyUrl("kl-05-11"), new { validFrom = today });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Apply_UnknownPreset_Is404()
    {
        var response = await api.As("SystemOwner").PostAsJsonAsync(ApplyUrl("nope"), new { validFrom = new DateOnly(2099, 4, 1) });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Apply_AsAccountant_Is403()
    {
        var response = await api.As("Accountant").PostAsJsonAsync(ApplyUrl("kl-05-11"), new { validFrom = new DateOnly(2099, 4, 2) });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
