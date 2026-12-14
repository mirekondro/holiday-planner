using System.Net;
using System.Net.Http.Json;

namespace BE.Api.Tests.Integration;

public record HolidayRequestJson(Guid Id, Guid EmployeeId, string Type, string Account, DateOnly? From, DateOnly? To,
                                 decimal Hours, bool IsMainHoliday, string Status, DateTimeOffset CreatedAt,
                                 DateTimeOffset? DecidedAt, string? Comment);
public record HolidayCostDayJson(DateOnly Date, decimal Hours);
public record HolidayRequestPreviewJson(decimal TotalHours, List<HolidayCostDayJson> Days, List<string> Errors);

[Collection(ApiCollection.Name)]
public class HolidayRequestsApiTests(ApiFactory api)
{
    private const string Url = "/api/holiday-requests";

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    private static DateOnly MondayOnOrAfter(DateOnly date)
    {
        while (date.DayOfWeek != DayOfWeek.Monday)
            date = date.AddDays(1);
        return date;
    }

    private static DateOnly InTwoMonths => MondayOnOrAfter(Today.AddMonths(2));
    private static DateOnly NextWeek => MondayOnOrAfter(Today.AddDays(1));

    private static object Body(DateOnly from, DateOnly to) =>
        new { account = "Weeks1to5", from, to, isMainHoliday = false };

    private async Task<(Guid EmployeeId, HttpClient Client)> NewEmployee()
    {
        var response = await api.As("SystemOwner").PostAsJsonAsync("/api/employees", TestData.NewEmployee());
        response.EnsureSuccessStatusCode();
        var employee = (await response.Content.ReadFromJsonAsync<EmployeeJson>(TestData.Json))!;
        return (employee.Id, api.As("Employee", employee.Id));
    }

    private static async Task<HolidayRequestJson> Read(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<HolidayRequestJson>(TestData.Json))!;

    [Fact]
    public async Task Create_WithoutToken_Is401() =>
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await api.Anonymous().PostAsJsonAsync(Url, Body(InTwoMonths, InTwoMonths))).StatusCode);

    [Fact]
    public async Task Create_AsAccountant_Is403() =>
        Assert.Equal(HttpStatusCode.Forbidden,
            (await api.As("Accountant").PostAsJsonAsync(Url, Body(InTwoMonths, InTwoMonths))).StatusCode);

    [Fact]
    public async Task Create_ValidRequest_IsPendingAndCostsHoursFromSchedule()
    {
        var (employeeId, client) = await NewEmployee();

        var response = await client.PostAsJsonAsync(Url, Body(InTwoMonths, InTwoMonths.AddDays(1)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await Read(response);
        Assert.Equal(employeeId, created.EmployeeId);
        Assert.Equal("Pending", created.Status);
        Assert.Equal(15m, created.Hours);
    }

    [Fact]
    public async Task Create_WithTooShortNotice_Is400()
    {
        var (_, client) = await NewEmployee();

        var response = await client.PostAsJsonAsync(Url, Body(NextWeek, NextWeek));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("TooShortNotice", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Preview_ReturnsCostAndErrors_WithoutSaving()
    {
        var (_, client) = await NewEmployee();

        var response = await client.PostAsJsonAsync($"{Url}/preview", Body(NextWeek, NextWeek.AddDays(4)));
        var preview = (await response.Content.ReadFromJsonAsync<HolidayRequestPreviewJson>(TestData.Json))!;

        Assert.Equal(37m, preview.TotalHours);
        Assert.Equal(5, preview.Days.Count);
        Assert.Contains("TooShortNotice", preview.Errors);
        Assert.Empty((await client.GetFromJsonAsync<List<HolidayRequestJson>>($"{Url}/mine", TestData.Json))!);
    }

    [Fact]
    public async Task Create_OverlappingRequest_Is409()
    {
        var (_, client) = await NewEmployee();

        await client.PostAsJsonAsync(Url, Body(InTwoMonths, InTwoMonths.AddDays(2)));
        var overlapping = await client.PostAsJsonAsync(Url, Body(InTwoMonths.AddDays(1), InTwoMonths.AddDays(1)));

        Assert.Equal(HttpStatusCode.Conflict, overlapping.StatusCode);
    }

    [Fact]
    public async Task Mine_ReturnsOnlyOwnRequests()
    {
        var (annaId, anna) = await NewEmployee();
        var (_, peter) = await NewEmployee();
        await anna.PostAsJsonAsync(Url, Body(InTwoMonths, InTwoMonths));
        await peter.PostAsJsonAsync(Url, Body(InTwoMonths, InTwoMonths));

        var mine = (await anna.GetFromJsonAsync<List<HolidayRequestJson>>($"{Url}/mine", TestData.Json))!;

        Assert.Single(mine);
        Assert.Equal(annaId, mine[0].EmployeeId);
    }

    [Fact]
    public async Task Withdraw_PendingRequest_Works_AndSecondTimeIs409()
    {
        var (_, client) = await NewEmployee();
        var created = await Read(await client.PostAsJsonAsync(Url, Body(InTwoMonths, InTwoMonths)));

        var first = await client.PostAsync($"{Url}/{created.Id}/withdraw", null);
        var second = await client.PostAsync($"{Url}/{created.Id}/withdraw", null);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("Withdrawn", (await Read(first)).Status);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Withdraw_SomeoneElsesRequest_Is404()
    {
        var (_, anna) = await NewEmployee();
        var (_, peter) = await NewEmployee();
        var annasRequest = await Read(await anna.PostAsJsonAsync(Url, Body(InTwoMonths, InTwoMonths)));

        var response = await peter.PostAsync($"{Url}/{annasRequest.Id}/withdraw", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}