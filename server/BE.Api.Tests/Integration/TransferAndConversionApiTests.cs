using System.Net;
using System.Net.Http.Json;

namespace BE.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public class TransferAndConversionApiTests(ApiFactory api)
{
    private const string TransfersUrl = "/api/holiday-requests/transfers";

    private async Task<(Guid Id, HttpClient Client)> NewEmployee()
    {
        var response = await api.As("SystemOwner").PostAsJsonAsync("/api/employees", TestData.NewEmployee());
        response.EnsureSuccessStatusCode();
        var employee = (await response.Content.ReadFromJsonAsync<EmployeeJson>(TestData.Json))!;
        return (employee.Id, api.As("Employee", employee.Id));
    }

    private static object Transfer(decimal hours) => new { account = "Weeks1to5", hours };

    private static async Task<HolidayRequestJson> Read(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<HolidayRequestJson>(TestData.Json))!;

    private static async Task<List<EarningYearBalanceJson>> Weeks1to5Years(HttpClient client, string url) =>
        (await client.GetFromJsonAsync<EmployeeBalanceJson>(url, TestData.Json))!
        .Accounts.Single(a => a.Account == "Weeks1to5").EarningYears;

    [Fact]
    public async Task Transfer_UpToOneWeek_IsPendingUntilApproved()
    {
        var (_, employee) = await NewEmployee();

        var response = await employee.PostAsJsonAsync(TransfersUrl, Transfer(37m));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var transfer = await Read(response);
        Assert.Equal("Transfer", transfer.Type);
        Assert.Equal("Pending", transfer.Status);
    }

    [Fact]
    public async Task ApprovedTransfer_MovesTheHoursFromTheOldestYear()
    {
        var (_, employee) = await NewEmployee();
        var before = (await Weeks1to5Years(employee, "/api/balances/me"))[0];
        var transfer = await Read(await employee.PostAsJsonAsync(TransfersUrl, Transfer(20m)));

        var approve = await api.As("Accountant").PostAsJsonAsync($"/api/approvals/{transfer.Id}/approve", new { });

        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        var after = (await Weeks1to5Years(employee, "/api/balances/me")).Single(y => y.EarningYear == before.EarningYear);
        Assert.Equal(before.Balance - 20m, after.Balance);
    }

    [Fact]
    public async Task Transfer_MoreThanOneWeek_Is400()
    {
        var (_, employee) = await NewEmployee();

        Assert.Equal(HttpStatusCode.BadRequest, (await employee.PostAsJsonAsync(TransfersUrl, Transfer(38m))).StatusCode);
    }

    [Fact]
    public async Task SecondTransfer_OverOneWeekInTotal_Is400()
    {
        var (_, employee) = await NewEmployee();

        await employee.PostAsJsonAsync(TransfersUrl, Transfer(30m));
        var second = await employee.PostAsJsonAsync(TransfersUrl, Transfer(10m));

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Transfer_AsAccountant_Is403() =>
        Assert.Equal(HttpStatusCode.Forbidden,
            (await api.As("Accountant").PostAsJsonAsync(TransfersUrl, Transfer(10m))).StatusCode);

    [Fact]
    public async Task ScheduleChange_ConvertsTheBalanceSoTheDaysStayTheSame()
    {
        var (id, _) = await NewEmployee();
        var accountant = api.As("Accountant");
        var changeOn = new DateOnly(2026, 6, 1);
        var url = $"/api/balances/{id}?on={changeOn:yyyy-MM-dd}";
        var before = (await Weeks1to5Years(accountant, url))[0];

        var response = await accountant.PostAsJsonAsync($"/api/employees/{id}/schedules",
            new { validFrom = changeOn, days = TestData.PartTimeWeek() });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var after = (await Weeks1to5Years(accountant, url)).Single(y => y.EarningYear == before.EarningYear);
        Assert.Equal(Math.Round(before.Balance * 20m / 37m, 2, MidpointRounding.AwayFromZero), after.Balance);
    }
}
