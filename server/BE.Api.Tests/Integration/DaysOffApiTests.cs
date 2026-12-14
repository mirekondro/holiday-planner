using System.Net;
using System.Net.Http.Json;

namespace BE.Api.Tests.Integration;

public record DayOffJson(Guid Id, DateOnly Day, string Name, string Type);

[Collection(ApiCollection.Name)]
public class DaysOffApiTests(ApiFactory api)
{
    [Fact]
    public async Task List_WithoutToken_Is401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Anonymous().GetAsync("/api/days-off?year=2026")).StatusCode);

    [Fact]
    public async Task ImportDanish_AddsHolidaysOnceAndEveryoneCanRead()
    {
        var owner = api.As("SystemOwner");

        var first = await owner.PostAsJsonAsync("/api/days-off/import-danish/2031", new { includeCompanyDays = true });
        var second = await owner.PostAsJsonAsync("/api/days-off/import-danish/2031", new { includeCompanyDays = true });

        Assert.Equal(12, (await first.Content.ReadFromJsonAsync<List<DayOffJson>>(TestData.Json))!.Count); // 10 + 24/12 + 31/12
        Assert.Empty((await second.Content.ReadFromJsonAsync<List<DayOffJson>>(TestData.Json))!);

        var days = await api.As("Employee", Guid.NewGuid()).GetFromJsonAsync<List<DayOffJson>>("/api/days-off?year=2031", TestData.Json);
        Assert.Equal(12, days!.Count);
        Assert.Contains(days, d => d.Name == "Juleaftensdag" && d.Type == "CompanyDayOff");
        Assert.Equal(days.OrderBy(d => d.Day), days); // sorted by date
    }

    [Fact]
    public async Task Create_AsEmployee_Is403()
    {
        var response = await api.As("Employee", Guid.NewGuid())
            .PostAsJsonAsync("/api/days-off", new { day = new DateOnly(2032, 6, 5), name = "Grundlovsdag", type = "CompanyDayOff" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_SameDayTwice_Is409_AndDeleteRemovesIt()
    {
        var owner = api.As("SystemOwner");
        var body = new { day = new DateOnly(2032, 6, 5), name = "Grundlovsdag", type = "CompanyDayOff" };

        var created = await owner.PostAsJsonAsync("/api/days-off", body);
        var duplicate = await owner.PostAsJsonAsync("/api/days-off", body);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var id = (await created.Content.ReadFromJsonAsync<DayOffJson>(TestData.Json))!.Id;
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/days-off/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.DeleteAsync($"/api/days-off/{id}")).StatusCode);
    }

    [Fact]
    public async Task Create_WithoutName_Is400()
    {
        var response = await api.As("SystemOwner")
            .PostAsJsonAsync("/api/days-off", new { day = new DateOnly(2032, 7, 1), name = "", type = "CompanyDayOff" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
