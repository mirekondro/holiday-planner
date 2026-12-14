using System.Net;
using System.Net.Http.Json;

namespace BE.Api.Tests.Integration;

public record SettlementItemJson(string Account, int EarningYear, string Kind, string Reason, decimal Hours);
public record SettlementJson(Guid EmployeeId, DateOnly On, DateOnly? EmploymentEnd, List<SettlementItemJson> Items);

[Collection(ApiCollection.Name)]
public class SettlementsApiTests(ApiFactory api)
{
    private const string Url = "/api/settlements";

    private async Task<Guid> NewEmployee()
    {
        var response = await api.As("SystemOwner").PostAsJsonAsync("/api/employees", TestData.NewEmployee());
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EmployeeJson>(TestData.Json))!.Id;
    }

    [Fact]
    public async Task Preview_AfterTheUsagePeriod_SplitsIntoPayoutAndHolidayFund()
    {
        var id = await NewEmployee();

        var settlement = (await api.As("Accountant").GetFromJsonAsync<SettlementJson>($"{Url}/{id}?on=2028-01-01", TestData.Json))!;

        Assert.Contains(settlement.Items, i => i is { Account: "Weeks1to5", EarningYear: 2026, Kind: "Payout", Hours: 37m });
        Assert.Contains(settlement.Items, i => i is { Account: "Weeks1to5", EarningYear: 2026, Kind: "HolidayFund", Hours: 148m });
    }

    [Fact]
    public async Task Record_ForAnEmployeeWhoLeft_FlagsEverythingForPayoutOnce()
    {
        var id = await NewEmployee();
        await api.As("SystemOwner").PostAsJsonAsync($"/api/employees/{id}/deactivate", new { employmentEnd = new DateOnly(2026, 11, 30) });
        var accountant = api.As("Accountant");

        var first = (await (await accountant.PostAsync($"{Url}/{id}", null)).Content
            .ReadFromJsonAsync<List<SettlementItemJson>>(TestData.Json))!;
        var second = (await (await accountant.PostAsync($"{Url}/{id}", null)).Content
            .ReadFromJsonAsync<List<SettlementItemJson>>(TestData.Json))!;

        Assert.NotEmpty(first);
        Assert.All(first, i => Assert.Equal("Payout", i.Kind));
        Assert.All(first, i => Assert.Equal("Leaving", i.Reason));
        Assert.Empty(second);
    }

    [Fact]
    public async Task Settlements_AsEmployee_Is403()
    {
        var id = await NewEmployee();

        Assert.Equal(HttpStatusCode.Forbidden, (await api.As("Employee", id).GetAsync($"{Url}/{id}")).StatusCode);
    }

    [Fact]
    public async Task UnknownEmployee_Is404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await api.As("Accountant").GetAsync($"{Url}/{Guid.NewGuid()}")).StatusCode);
}
