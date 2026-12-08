using System.Net;
using System.Net.Http.Json;

namespace BE.Api.Tests.Integration;

public record BalanceWarningJson(string Kind, string Account, DateOnly On, decimal Hours);
public record BalanceOverviewRowJson(Guid EmployeeId, string Name, string Email, decimal WeeklyHours,
    decimal Weeks1to5Hours, decimal? Weeks1to5Days, decimal Week6Hours, decimal? Week6Days,
    decimal PendingHours, int PendingRequests, List<BalanceWarningJson> Warnings);
public record BalanceOverviewJson(DateOnly On, List<BalanceOverviewRowJson> Employees,
    decimal TotalWeeks1to5Hours, decimal TotalWeek6Hours, int TotalPendingRequests);

[Collection(ApiCollection.Name)]
public class BalanceOverviewApiTests(ApiFactory api)
{
    private const string Url = "/api/balances/overview";

    private static DateOnly MondayInTwoMonths()
    {
        var date = DateOnly.FromDateTime(DateTime.Now).AddMonths(2);
        while (date.DayOfWeek != DayOfWeek.Monday) date = date.AddDays(1);
        return date;
    }

    private async Task<Guid> NewEmployee(string? start = null)
    {
        var body = new
        {
            firstName = "Overview",
            lastName = Guid.NewGuid().ToString("N")[..8],
            email = TestData.UniqueEmail("overview"),
            employmentStart = start is null ? new DateOnly(2025, 1, 1) : DateOnly.Parse(start),
            schedule = TestData.FullTimeWeek(),
        };
        var response = await api.As("SystemOwner").PostAsJsonAsync("/api/employees", body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EmployeeJson>(TestData.Json))!.Id;
    }

    [Fact]
    public async Task AsEmployee_Is403() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await api.As("Employee", Guid.NewGuid()).GetAsync(Url)).StatusCode);

    [Fact]
    public async Task AsAccountant_ShowsBalancesInHoursAndDays_AndPendingRequests()
    {
        var id = await NewEmployee();
        var monday = MondayInTwoMonths();
        var request = await api.As("Employee", id).PostAsJsonAsync("/api/holiday-requests",
            new { account = "Weeks1to5", from = monday, to = monday.AddDays(1), isMainHoliday = false });
        request.EnsureSuccessStatusCode();

        var overview = await api.As("Accountant").GetFromJsonAsync<BalanceOverviewJson>(Url, TestData.Json);

        var row = Assert.Single(overview!.Employees, e => e.EmployeeId == id);
        Assert.Equal(37m, row.WeeklyHours);
        Assert.True(row.Weeks1to5Hours > 0);
        Assert.InRange(row.Weeks1to5Days!.Value, row.Weeks1to5Hours / 7.4m - 0.01m, row.Weeks1to5Hours / 7.4m + 0.01m); // 37 h / 5 = 7.4 h per day
        Assert.Equal(1, row.PendingRequests);
        Assert.True(row.PendingHours > 0);
        Assert.True(overview.TotalPendingRequests >= 1);
    }

    [Fact]
    public async Task LeavesOutPeopleWhoAreNotEmployedOnTheDate()
    {
        var future = await NewEmployee(start: "2040-01-01");

        var overview = await api.As("SystemOwner").GetFromJsonAsync<BalanceOverviewJson>(Url, TestData.Json);

        Assert.DoesNotContain(overview!.Employees, e => e.EmployeeId == future);
    }
}
