using System.Net;
using System.Net.Http.Json;

namespace BE.Api.Tests.Integration;

public record EarningYearBalanceJson(int EarningYear, DateOnly EarnedFrom, DateOnly EarnedTo, DateOnly UsableFrom,
    DateOnly ExpiresOn, decimal Accrued, decimal Ledger, decimal Balance);
public record AccountBalanceJson(string Account, decimal Available, decimal NotYetUsable, decimal Pending,
    List<EarningYearBalanceJson> EarningYears);
public record EmployeeBalanceJson(Guid EmployeeId, DateOnly On, decimal WeeklyHours, List<AccountBalanceJson> Accounts);
public record BalancePointJson(DateOnly Date, decimal Weeks1to5, decimal Week6);

[Collection(ApiCollection.Name)]
public class BalancesApiTests(ApiFactory api)
{
    private const string Url = "/api/balances";

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    private static DateOnly InTwoMonths
    {
        get
        {
            var date = Today.AddMonths(2);
            while (date.DayOfWeek != DayOfWeek.Monday)
                date = date.AddDays(1);
            return date;
        }
    }

    private async Task<(Guid Id, HttpClient Client)> NewEmployee()
    {
        var response = await api.As("SystemOwner").PostAsJsonAsync("/api/employees", TestData.NewEmployee());
        response.EnsureSuccessStatusCode();
        var employee = (await response.Content.ReadFromJsonAsync<EmployeeJson>(TestData.Json))!;
        return (employee.Id, api.As("Employee", employee.Id));
    }

    private static async Task<Guid> CreateRequest(HttpClient employee)
    {
        var body = new { account = "Weeks1to5", from = InTwoMonths, to = InTwoMonths.AddDays(1), isMainHoliday = false };
        var response = await employee.PostAsJsonAsync("/api/holiday-requests", body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<HolidayRequestJson>(TestData.Json))!.Id;
    }

    private static async Task<AccountBalanceJson> Weeks1to5(HttpClient client, string url) =>
        (await client.GetFromJsonAsync<EmployeeBalanceJson>(url, TestData.Json))!
        .Accounts.Single(a => a.Account == "Weeks1to5");

    [Fact]
    public async Task Mine_WithoutToken_Is401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Anonymous().GetAsync($"{Url}/me")).StatusCode);

    [Fact]
    public async Task Mine_ReturnsBothAccountsForToday()
    {
        var (_, employee) = await NewEmployee();

        var balance = (await employee.GetFromJsonAsync<EmployeeBalanceJson>($"{Url}/me", TestData.Json))!;

        Assert.Equal(Today, balance.On);
        Assert.Equal(37m, balance.WeeklyHours);
        Assert.Equal(new[] { "Weeks1to5", "Week6" }, balance.Accounts.Select(a => a.Account));
        Assert.True(balance.Accounts[0].Available > 0m);
    }

    [Fact]
    public async Task Mine_PendingRequest_IsShownAsPending()
    {
        var (_, employee) = await NewEmployee();
        await CreateRequest(employee);

        Assert.Equal(15m, (await Weeks1to5(employee, $"{Url}/me")).Pending);
    }

    [Fact]
    public async Task Mine_ApprovedRequest_LowersAvailable()
    {
        var (_, employee) = await NewEmployee();
        var before = await Weeks1to5(employee, $"{Url}/me");
        var requestId = await CreateRequest(employee);

        await api.As("Accountant").PostAsJsonAsync($"/api/approvals/{requestId}/approve", new { });
        var after = await Weeks1to5(employee, $"{Url}/me");

        Assert.Equal(before.Available - 15m, after.Available);
        Assert.Equal(0m, after.Pending);
    }

    [Fact]
    public async Task MyProjection_StartsTodayWithOnePointPerMonth()
    {
        var (_, employee) = await NewEmployee();

        var points = (await employee.GetFromJsonAsync<List<BalancePointJson>>($"{Url}/me/projection?months=6", TestData.Json))!;

        Assert.Equal(7, points.Count);
        Assert.Equal(Today, points[0].Date);
        Assert.All(points.Skip(1), p => Assert.Equal(1, p.Date.Day));
    }

    [Fact]
    public async Task MyProjection_TooManyMonths_Is400()
    {
        var (_, employee) = await NewEmployee();

        Assert.Equal(HttpStatusCode.BadRequest, (await employee.GetAsync($"{Url}/me/projection?months=100")).StatusCode);
    }

    [Fact]
    public async Task Employee_CannotReadAnotherEmployeesBalance_Is403()
    {
        var (otherId, _) = await NewEmployee();
        var (_, employee) = await NewEmployee();

        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync($"{Url}/{otherId}")).StatusCode);
    }

    [Fact]
    public async Task Accountant_CanReadEmployeeBalance()
    {
        var (employeeId, _) = await NewEmployee();

        var balance = (await api.As("Accountant").GetFromJsonAsync<EmployeeBalanceJson>($"{Url}/{employeeId}", TestData.Json))!;

        Assert.Equal(employeeId, balance.EmployeeId);
    }

    [Fact]
    public async Task UnknownEmployee_Is404() =>
        Assert.Equal(HttpStatusCode.NotFound,
            (await api.As("Accountant").GetAsync($"{Url}/{Guid.NewGuid()}")).StatusCode);
}