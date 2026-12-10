using System.Net;
using System.Net.Http.Json;
using BE.Infrastructure.Database;
using BE.Infrastructure.Entities;
using LinqToDB;
using Microsoft.Extensions.DependencyInjection;

namespace BE.Api.Tests.Integration;

public record CancellableHolidayJson(Guid HolidayRequestId, string Account, DateOnly From, DateOnly To, decimal Hours, bool IsMainHoliday);
public record EmployerCancellationJson(Guid CancellationId, Guid HolidayRequestId, Guid EmployeeId, string Account,
    DateOnly From, DateOnly To, decimal ReturnedHours, string Reason, string? LossNote, DateTimeOffset CancelledAt);

[Collection(ApiCollection.Name)]
public class EmployerCancellationApiTests(ApiFactory api)
{
    private const string Url = "/api/employer-cancellations";
    private const string Reason = "Annual audit moved to this week, the whole team is needed.";

    private static DateOnly MondayInTwoMonths()
    {
        var date = DateOnly.FromDateTime(DateTime.Now).AddMonths(2);
        while (date.DayOfWeek != DayOfWeek.Monday) date = date.AddDays(1);
        return date;
    }

    private async Task<Guid> NewEmployee()
    {
        var body = new
        {
            firstName = "Cancel",
            lastName = "Test",
            email = TestData.UniqueEmail("cancel"),
            employmentStart = new DateOnly(2025, 1, 1),
            schedule = TestData.FullTimeWeek(),
        };
        var response = await api.As("SystemOwner").PostAsJsonAsync("/api/employees", body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EmployeeJson>(TestData.Json))!.Id;
    }

    /// <summary>The real flow: the employee applies, the accountant approves (which uses hours in the ledger).</summary>
    private async Task<Guid> ApprovedHoliday(Guid employeeId, string account = "Weeks1to5")
    {
        var monday = MondayInTwoMonths();
        var created = await api.As("Employee", employeeId).PostAsJsonAsync("/api/holiday-requests",
            new { account, from = monday, to = monday.AddDays(1), isMainHoliday = false });
        created.EnsureSuccessStatusCode();
        var id = (await created.Content.ReadFromJsonAsync<HolidayRequestJson>(TestData.Json))!.Id;

        var approved = await api.As("Accountant").PostAsJsonAsync($"/api/approvals/{id}/approve", new { comment = (string?)null });
        approved.EnsureSuccessStatusCode();
        return id;
    }

    private async Task<decimal> Available(Guid employeeId, string account) =>
        (await api.As("Accountant").GetFromJsonAsync<EmployeeBalanceJson>($"/api/balances/{employeeId}", TestData.Json))!
        .Accounts.Single(a => a.Account == account).Available;

    private Task<HttpResponseMessage> Cancel(Guid holidayId, string reason = Reason, bool forceMajeure = false, string role = "Accountant") =>
        api.As(role, role == "Employee" ? Guid.NewGuid() : null).PostAsJsonAsync(Url,
            new { holidayRequestId = holidayId, reason, lossNote = "Booked flight to Mallorca", forceMajeure });

    [Fact]
    public async Task Cancel_ReturnsTheHoursAndTheHolidayDisappearsFromTheCalendar()
    {
        var employee = await NewEmployee();
        var before = await Available(employee, "Weeks1to5");
        var holiday = await ApprovedHoliday(employee);
        Assert.True(await Available(employee, "Weeks1to5") < before); // approval used hours

        var response = await Cancel(holiday);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var cancellation = (await response.Content.ReadFromJsonAsync<EmployerCancellationJson>(TestData.Json))!;
        Assert.Equal(15m, cancellation.ReturnedHours); // Monday + Tuesday, 7.5 h each
        Assert.Equal("Booked flight to Mallorca", cancellation.LossNote);
        Assert.Equal(before, await Available(employee, "Weeks1to5")); // everything is back

        var monday = MondayInTwoMonths();
        var calendar = await api.As("Accountant").GetFromJsonAsync<List<CalendarAbsenceJson>>(
            $"/api/calendar/absences?from={monday:yyyy-MM-dd}&to={monday.AddDays(6):yyyy-MM-dd}", TestData.Json);
        Assert.DoesNotContain(calendar!, a => a.RequestId == holiday);

        var history = await api.As("Accountant").GetFromJsonAsync<List<EmployerCancellationJson>>($"{Url}?employeeId={employee}", TestData.Json);
        Assert.Equal(Reason, Assert.Single(history!).Reason);

        // The dates are free again: the employee may apply for them once more.
        var again = await api.As("Employee", employee).PostAsJsonAsync("/api/holiday-requests",
            new { account = "Weeks1to5", from = monday, to = monday.AddDays(1), isMainHoliday = false });
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
    }

    [Fact]
    public async Task Cancellable_ListsOnlyFutureApprovedHolidayThatIsNotCancelled()
    {
        var employee = await NewEmployee();
        var holiday = await ApprovedHoliday(employee);
        var list = $"{Url}/cancellable?employeeId={employee}";

        Assert.Contains((await api.As("Accountant").GetFromJsonAsync<List<CancellableHolidayJson>>(list, TestData.Json))!,
            h => h.HolidayRequestId == holiday);

        (await Cancel(holiday)).EnsureSuccessStatusCode();

        Assert.Empty((await api.As("Accountant").GetFromJsonAsync<List<CancellableHolidayJson>>(list, TestData.Json))!);
    }

    [Fact]
    public async Task CancelTwice_Is409()
    {
        var holiday = await ApprovedHoliday(await NewEmployee());
        (await Cancel(holiday)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict, (await Cancel(holiday)).StatusCode);
    }

    [Fact]
    public async Task WithoutReason_Is400() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Cancel(await ApprovedHoliday(await NewEmployee()), reason: "busy")).StatusCode);

    [Fact]
    public async Task Week6_NeedsForceMajeure()
    {
        var holiday = await ApprovedHoliday(await NewEmployee(), "Week6");

        Assert.Equal(HttpStatusCode.BadRequest, (await Cancel(holiday)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Cancel(holiday, forceMajeure: true)).StatusCode);
    }

    [Fact]
    public async Task HolidayThatHasStarted_CannotBeCancelled()
    {
        // Approved holiday that began yesterday – put straight into the database (the API would not accept it as new).
        var employee = await NewEmployee();
        var id = Guid.NewGuid();
        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDataConnection>();
            var yesterday = DateOnly.FromDateTime(DateTime.Now).AddDays(-1);
            await db.InsertAsync(new RequestEntity
            {
                Id = id, EmployeeId = employee, Type = "Holiday", Account = "Weeks1to5",
                StartDate = yesterday, EndDate = yesterday.AddDays(3), Hours = 30m, Status = "Approved",
                CreatedAt = DateTimeOffset.UtcNow.AddMonths(-2),
            });
        }

        var response = await Cancel(id);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("never be interrupted", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AsEmployee_Is403()
    {
        var holiday = await ApprovedHoliday(await NewEmployee());

        Assert.Equal(HttpStatusCode.Forbidden, (await Cancel(holiday, role: "Employee")).StatusCode);
    }
}
