using System.Net;
using System.Net.Http.Json;

namespace BE.Api.Tests.Integration;

public record RuleChangeJson(Guid Id, decimal Value, DateOnly ValidFrom);
public record RuleJson(string Key, decimal CurrentValue, decimal DefaultValue, List<RuleChangeJson> Changes);

[Collection(ApiCollection.Name)]
public class RulesApiTests(ApiFactory api)
{
    private const string Url = "/api/rules";

    private static object Body(string key, decimal value, DateOnly validFrom) => new { key, value, validFrom };

    private static async Task<RuleJson> Find(HttpClient client, string key) =>
        (await client.GetFromJsonAsync<List<RuleJson>>(Url, TestData.Json))!.Single(r => r.Key == key);

    [Fact]
    public async Task GetAll_WithoutToken_Is401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Anonymous().GetAsync(Url)).StatusCode);

    [Fact]
    public async Task GetAll_ListsEveryRuleWithTheBusinessEsbjergDefaults()
    {
        var rules = (await api.As("Employee").GetFromJsonAsync<List<RuleJson>>(Url, TestData.Json))!;

        Assert.Equal(8, rules.Count);
        var weeks1to5 = rules.Single(r => r.Key == "Weeks1to5HoursPerYear");
        Assert.Equal(185m, weeks1to5.DefaultValue);
        Assert.Equal(185m, weeks1to5.CurrentValue);
    }

    [Fact]
    public async Task Add_FutureValueAsOwner_IsStoredButDoesNotChangeTodaysValue()
    {
        var owner = api.As("SystemOwner");

        var response = await owner.PostAsJsonAsync(Url, Body("MainHolidayNoticeMonths", 4m, new DateOnly(2099, 1, 2)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var rule = await Find(owner, "MainHolidayNoticeMonths");
        Assert.Equal(3m, rule.CurrentValue);
        Assert.Contains(rule.Changes, c => c.Value == 4m && c.ValidFrom == new DateOnly(2099, 1, 2));
    }

    [Fact]
    public async Task Add_AsAccountant_Is403()
    {
        var response = await api.As("Accountant").PostAsJsonAsync(Url, Body("MainHolidayNoticeMonths", 4m, new DateOnly(2099, 1, 5)));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Add_StartingToday_Is400()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        var response = await api.As("SystemOwner").PostAsJsonAsync(Url, Body("OtherHolidayNoticeMonths", 2m, today));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Add_ValueOutOfRange_Is400()
    {
        var response = await api.As("SystemOwner").PostAsJsonAsync(Url, Body("MainHolidayFirstMonth", 13m, new DateOnly(2099, 1, 6)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Add_SameRuleAndDateTwice_Is409()
    {
        var owner = api.As("SystemOwner");
        var body = Body("FullTimeWeeklyHours", 36m, new DateOnly(2099, 1, 3));

        await owner.PostAsJsonAsync(Url, body);
        var second = await owner.PostAsJsonAsync(Url, body);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Remove_FutureValue_DeletesIt()
    {
        var owner = api.As("SystemOwner");
        var created = await owner.PostAsJsonAsync(Url, Body("OtherHolidayNoticeMonths", 2m, new DateOnly(2099, 1, 4)));
        var change = (await created.Content.ReadFromJsonAsync<RuleChangeJson>(TestData.Json))!;

        var response = await owner.DeleteAsync($"{Url}/{change.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain((await Find(owner, "OtherHolidayNoticeMonths")).Changes, c => c.Id == change.Id);
    }
}
