using System.Net;
using System.Net.Http.Json;

namespace BE.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public class CancellationRequestApiTests(ApiFactory api)
{
    private const string RequestsUrl = "/api/holiday-requests";

    private static DateOnly InTwoMonths
    {
        get
        {
            var date = DateOnly.FromDateTime(DateTime.Now).AddMonths(2);
            while (date.DayOfWeek != DayOfWeek.Monday)
                date = date.AddDays(1);
            return date;
        }
    }

    private static object Body() =>
        new { account = "Weeks1to5", from = InTwoMonths, to = InTwoMonths.AddDays(1), isMainHoliday = false };

    private async Task<HttpClient> NewEmployee()
    {
        var response = await api.As("SystemOwner").PostAsJsonAsync("/api/employees", TestData.NewEmployee());
        response.EnsureSuccessStatusCode();
        var employee = (await response.Content.ReadFromJsonAsync<EmployeeJson>(TestData.Json))!;
        return api.As("Employee", employee.Id);
    }

    private static async Task<HolidayRequestJson> Read(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<HolidayRequestJson>(TestData.Json))!;

    private static async Task<HolidayRequestJson> RequestHoliday(HttpClient employee)
    {
        var response = await employee.PostAsJsonAsync(RequestsUrl, Body());
        response.EnsureSuccessStatusCode();
        return await Read(response);
    }

    private async Task<HolidayRequestJson> ApprovedHoliday(HttpClient employee)
    {
        var holiday = await RequestHoliday(employee);
        (await api.As("Accountant").PostAsJsonAsync($"/api/approvals/{holiday.Id}/approve", new { })).EnsureSuccessStatusCode();
        return holiday;
    }

    private static Task<HttpResponseMessage> Cancel(HttpClient employee, Guid holidayId) =>
        employee.PostAsync($"{RequestsUrl}/{holidayId}/cancel", null);

    private static async Task<decimal> Available(HttpClient employee) =>
        (await employee.GetFromJsonAsync<EmployeeBalanceJson>("/api/balances/me", TestData.Json))!
        .Accounts.Single(a => a.Account == "Weeks1to5").Available;

    [Fact]
    public async Task Cancel_ApprovedHoliday_CreatesAPendingCancellation()
    {
        var employee = await NewEmployee();
        var holiday = await ApprovedHoliday(employee);

        var response = await Cancel(employee, holiday.Id);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var cancellation = await Read(response);
        Assert.Equal("Cancellation", cancellation.Type);
        Assert.Equal("Pending", cancellation.Status);
        Assert.Equal(15m, cancellation.Hours);
    }

    [Fact]
    public async Task ApprovedCancellation_ReturnsTheHours_AndFreesTheDates()
    {
        var employee = await NewEmployee();
        var holiday = await ApprovedHoliday(employee);
        var before = await Available(employee);
        var cancellation = await Read(await Cancel(employee, holiday.Id));

        var approve = await api.As("Accountant").PostAsJsonAsync($"/api/approvals/{cancellation.Id}/approve", new { });

        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);
        Assert.Equal(before + 15m, await Available(employee));
        Assert.Equal(HttpStatusCode.Created, (await employee.PostAsJsonAsync(RequestsUrl, Body())).StatusCode);
    }

    [Fact]
    public async Task DeclinedCancellation_KeepsTheHoliday()
    {
        var employee = await NewEmployee();
        var holiday = await ApprovedHoliday(employee);
        var before = await Available(employee);
        var cancellation = await Read(await Cancel(employee, holiday.Id));

        await api.As("Accountant").PostAsJsonAsync($"/api/approvals/{cancellation.Id}/decline", new { comment = "Needed that week" });

        Assert.Equal(before, await Available(employee));
        Assert.Equal(HttpStatusCode.Created, (await Cancel(employee, holiday.Id)).StatusCode);
    }

    [Fact]
    public async Task Cancel_PendingHoliday_Is400()
    {
        var employee = await NewEmployee();
        var holiday = await RequestHoliday(employee);

        Assert.Equal(HttpStatusCode.BadRequest, (await Cancel(employee, holiday.Id)).StatusCode);
    }

    [Fact]
    public async Task Cancel_Twice_Is409()
    {
        var employee = await NewEmployee();
        var holiday = await ApprovedHoliday(employee);

        await Cancel(employee, holiday.Id);

        Assert.Equal(HttpStatusCode.Conflict, (await Cancel(employee, holiday.Id)).StatusCode);
    }

    [Fact]
    public async Task Cancel_AnotherEmployeesHoliday_Is404()
    {
        var holiday = await ApprovedHoliday(await NewEmployee());
        var someoneElse = await NewEmployee();

        Assert.Equal(HttpStatusCode.NotFound, (await Cancel(someoneElse, holiday.Id)).StatusCode);
    }
}
