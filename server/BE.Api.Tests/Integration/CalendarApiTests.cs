using System.Net;
using System.Net.Http.Json;
using BE.Infrastructure.Database;
using BE.Infrastructure.Entities;
using LinqToDB;
using Microsoft.Extensions.DependencyInjection;

namespace BE.Api.Tests.Integration;

public record CalendarAbsenceJson(Guid RequestId, Guid EmployeeId, DateOnly From, DateOnly To, string Account, string Status);

[Collection(ApiCollection.Name)]
public class CalendarApiTests(ApiFactory api)
{
    // A month no other test uses, so the results only contain what this class inserts.
    private const string Url = "/api/calendar/absences?from=2033-03-01&to=2033-03-31";

    private async Task<Guid> NewEmployee()
    {
        var response = await api.As("SystemOwner").PostAsJsonAsync("/api/employees", TestData.NewEmployee());
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EmployeeJson>(TestData.Json))!.Id;
    }

    /// <summary>Puts a request straight into the database – this class tests the calendar, not request validation.</summary>
    private async Task<Guid> Insert(Guid employeeId, string from, string to, string status = "Approved",
                                    string type = "Holiday", Guid? relatedTo = null, string account = "Weeks1to5")
    {
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDataConnection>();
        var id = Guid.NewGuid();
        await db.InsertAsync(new RequestEntity
        {
            Id = id,
            EmployeeId = employeeId,
            Type = type,
            Account = account,
            StartDate = DateOnly.Parse(from),
            EndDate = DateOnly.Parse(to),
            Hours = 7.5m,
            Status = status,
            RelatedRequestId = relatedTo,
            CreatedAt = DateTimeOffset.UtcNow,
        });
        return id;
    }

    [Fact]
    public async Task WithoutToken_Is401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Anonymous().GetAsync(Url)).StatusCode);

    [Fact]
    public async Task ReturnsApprovedAndPending_ButNotDeclinedWithdrawnOrCancelled()
    {
        var anna = await NewEmployee();
        var bo = await NewEmployee();

        var approved = await Insert(anna, "2033-03-07", "2033-03-11");
        var pending = await Insert(bo, "2033-03-14", "2033-03-15", status: "Pending", account: "Week6");
        await Insert(anna, "2033-03-21", "2033-03-22", status: "Declined");
        await Insert(bo, "2033-03-23", "2033-03-24", status: "Withdrawn");
        var cancelled = await Insert(anna, "2033-03-28", "2033-03-29");
        await Insert(anna, "2033-03-28", "2033-03-29", type: "Cancellation", relatedTo: cancelled);
        await Insert(bo, "2033-05-02", "2033-05-06"); // outside the month

        // Any employee may read the calendar – not only managers.
        var absences = await api.As("Employee", bo).GetFromJsonAsync<List<CalendarAbsenceJson>>(Url, TestData.Json);

        var ours = absences!.Where(a => a.EmployeeId == anna || a.EmployeeId == bo).ToList();
        Assert.Equal([approved, pending], ours.Select(a => a.RequestId)); // sorted by start date
        Assert.Equal("Week6", ours[1].Account);
        Assert.Equal("Pending", ours[1].Status);
    }

    [Fact]
    public async Task IncludesHolidayOverlappingTheStartOfTheRange()
    {
        var anna = await NewEmployee();
        var id = await Insert(anna, "2033-02-25", "2033-03-02");

        var absences = await api.As("Accountant").GetFromJsonAsync<List<CalendarAbsenceJson>>(Url, TestData.Json);

        Assert.Contains(absences!, a => a.RequestId == id);
    }

    [Theory]
    [InlineData("/api/calendar/absences?from=2033-03-31&to=2033-03-01")] // backwards
    [InlineData("/api/calendar/absences?from=2030-01-01&to=2033-01-01")] // too long
    public async Task InvalidRange_Is400(string url) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await api.As("Accountant").GetAsync(url)).StatusCode);
}
