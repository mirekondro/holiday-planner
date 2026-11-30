using System.Net;
using System.Net.Http.Json;

namespace BE.Api.Tests.Integration;

public record RequestForApprovalJson(HolidayRequestJson Request, string EmployeeName, decimal AvailableHours);

[Collection(ApiCollection.Name)]
public class ApprovalsApiTests(ApiFactory api)
{
    private const string RequestsUrl = "/api/holiday-requests";
    private const string ApprovalsUrl = "/api/approvals";

    private static DateOnly MondayOnOrAfter(DateOnly date)
    {
        while (date.DayOfWeek != DayOfWeek.Monday)
            date = date.AddDays(1);
        return date;
    }

    private static DateOnly InTwoMonths => MondayOnOrAfter(DateOnly.FromDateTime(DateTime.Now).AddMonths(2));

    private static object Body(DateOnly from, DateOnly to) =>
        new { account = "Weeks1to5", from, to, isMainHoliday = false };

    private async Task<HttpClient> NewEmployee()
    {
        var response = await api.As("SystemOwner").PostAsJsonAsync("/api/employees", TestData.NewEmployee());
        response.EnsureSuccessStatusCode();
        var employee = (await response.Content.ReadFromJsonAsync<EmployeeJson>(TestData.Json))!;
        return api.As("Employee", employee.Id);
    }

    private static async Task<HolidayRequestJson> CreateRequest(HttpClient employee, DateOnly from, DateOnly to)
    {
        var response = await employee.PostAsJsonAsync(RequestsUrl, Body(from, to));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<HolidayRequestJson>(TestData.Json))!;
    }

    private static async Task<HolidayRequestJson> Read(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<HolidayRequestJson>(TestData.Json))!;

    private async Task<RequestForApprovalJson> FindPending(HttpClient accountant, Guid requestId) =>
        (await accountant.GetFromJsonAsync<List<RequestForApprovalJson>>(ApprovalsUrl, TestData.Json))!
        .Single(p => p.Request.Id == requestId);

    [Fact]
    public async Task Pending_AsEmployee_Is403()
    {
        var employee = await NewEmployee();

        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync(ApprovalsUrl)).StatusCode);
    }

    [Fact]
    public async Task Pending_ShowsTheRequestWithEmployeeNameAndAvailableHours()
    {
        var employee = await NewEmployee();
        var request = await CreateRequest(employee, InTwoMonths, InTwoMonths.AddDays(1));

        var pending = await FindPending(api.As("Accountant"), request.Id);

        Assert.Equal("Anna Hansen", pending.EmployeeName);
        Assert.True(pending.AvailableHours > 15m);
    }

    [Fact]
    public async Task Approve_MarksApproved_AndUsesHoursFromTheBalance()
    {
        var accountant = api.As("Accountant");
        var employee = await NewEmployee();
        var first = await CreateRequest(employee, InTwoMonths, InTwoMonths.AddDays(1));
        var second = await CreateRequest(employee, InTwoMonths.AddDays(7), InTwoMonths.AddDays(7));
        var availableBefore = (await FindPending(accountant, second.Id)).AvailableHours;

        var response = await accountant.PostAsJsonAsync($"{ApprovalsUrl}/{first.Id}/approve", new { comment = "Enjoy" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var approved = await Read(response);
        Assert.Equal("Approved", approved.Status);
        Assert.Equal("Enjoy", approved.Comment);
        Assert.NotNull(approved.DecidedAt);
        Assert.Equal(availableBefore - 15m, (await FindPending(accountant, second.Id)).AvailableHours);
    }

    [Fact]
    public async Task Approve_Twice_Is409()
    {
        var accountant = api.As("Accountant");
        var request = await CreateRequest(await NewEmployee(), InTwoMonths, InTwoMonths);

        await accountant.PostAsJsonAsync($"{ApprovalsUrl}/{request.Id}/approve", new { });
        var second = await accountant.PostAsJsonAsync($"{ApprovalsUrl}/{request.Id}/approve", new { });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Decline_MarksDeclined_AndCannotBeApprovedAfterwards()
    {
        var accountant = api.As("Accountant");
        var request = await CreateRequest(await NewEmployee(), InTwoMonths, InTwoMonths);

        var declined = await accountant.PostAsJsonAsync($"{ApprovalsUrl}/{request.Id}/decline", new { comment = "Busy week" });
        var approve = await accountant.PostAsJsonAsync($"{ApprovalsUrl}/{request.Id}/approve", new { });

        Assert.Equal("Declined", (await Read(declined)).Status);
        Assert.Equal(HttpStatusCode.Conflict, approve.StatusCode);
    }

    [Fact]
    public async Task Approve_WithdrawnRequest_Is409()
    {
        var employee = await NewEmployee();
        var request = await CreateRequest(employee, InTwoMonths, InTwoMonths);
        await employee.PostAsync($"{RequestsUrl}/{request.Id}/withdraw", null);

        var response = await api.As("Accountant").PostAsJsonAsync($"{ApprovalsUrl}/{request.Id}/approve", new { });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Approve_UnknownRequest_Is404()
    {
        var response = await api.As("Accountant").PostAsJsonAsync($"{ApprovalsUrl}/{Guid.NewGuid()}/approve", new { });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}