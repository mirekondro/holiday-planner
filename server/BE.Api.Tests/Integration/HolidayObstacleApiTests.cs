using System.Net;
using System.Net.Http.Json;
using BE.Domain.Holiday;
using BE.Infrastructure.Database;
using BE.Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.DependencyInjection;

namespace BE.Api.Tests.Integration;

public record ObstacleHolidayJson(Guid HolidayRequestId, string Account, DateOnly From, DateOnly To, decimal Hours, bool IsMainHoliday);
public record HolidayObstacleDayJson(DateOnly Date, decimal Hours, bool Replaced);
public record HolidayObstacleJson(Guid Id, Guid HolidayRequestId, Guid EmployeeId, string Account, DateOnly HolidayFrom,
    DateOnly HolidayTo, string Kind, DateOnly SickFrom, DateOnly SickTo, bool DocumentationReceived, int WaitingDays,
    decimal ReturnedHours, string? Note, List<HolidayObstacleDayJson> Days, DateTimeOffset RegisteredAt);

[Collection(ApiCollection.Name)]
public class HolidayObstacleApiTests(ApiFactory api)
{
    private const string Url = "/api/holiday-obstacles";

    // A two-week holiday in the past: Monday 2 – Friday 13 March 2026 (no public holidays).
    // Full-time week: Monday–Thursday 7.5 h, Friday 7 h → 37 h a week, 74 h in total.
    private static readonly DateOnly Start = new(2026, 3, 2);
    private static readonly DateOnly End = new(2026, 3, 13);

    private async Task<Guid> NewEmployee()
    {
        var body = new
        {
            firstName = "Ill",
            lastName = "Test",
            email = TestData.UniqueEmail("ill"),
            employmentStart = new DateOnly(2024, 1, 1),
            schedule = TestData.FullTimeWeek(),
        };
        var response = await api.As("SystemOwner").PostAsJsonAsync("/api/employees", body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EmployeeJson>(TestData.Json))!.Id;
    }

    /// <summary>
    /// Approved holiday that has already happened, with the 'Usage' ledger entry its approval would have written.
    /// Put straight into the database – the API would not accept holiday in the past as new.
    /// </summary>
    private async Task<Guid> PastApprovedHoliday(Guid employeeId, string account = "Weeks1to5", DateOnly? start = null,
        DateOnly? end = null, decimal hours = 74m)
    {
        var from = start ?? Start;
        var id = Guid.NewGuid();
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDataConnection>();

        await db.InsertAsync(new RequestEntity
        {
            Id = id, EmployeeId = employeeId, Type = "Holiday", Account = account,
            StartDate = from, EndDate = end ?? End, Hours = hours, Status = "Approved",
            CreatedAt = DateTimeOffset.UtcNow.AddMonths(-12),
        });
        await db.InsertAsync(new LedgerEntryEntity
        {
            Id = Guid.NewGuid(), EmployeeId = employeeId, Account = account,
            EarningYear = HolidayYear.EarningYearFor(Enum.Parse<HolidayAccount>(account), from),
            EntryDate = from, Type = "Usage", Hours = -hours, RequestId = id, CreatedAt = DateTimeOffset.UtcNow,
        });
        return id;
    }

    private async Task<decimal> ReturnedInLedger(Guid employeeId)
    {
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDataConnection>();
        return await db.LedgerEntries
            .Where(e => e.EmployeeId == employeeId && e.Type == "ObstacleReturn")
            .SumAsync(e => e.Hours);
    }

    private Task<HttpResponseMessage> Register(Guid holidayId, DateOnly sickFrom, DateOnly sickTo,
        bool documentation = true, bool week6SpecialCase = false, string role = "Accountant") =>
        api.As(role, role == "Employee" ? Guid.NewGuid() : null).PostAsJsonAsync(Url, new
        {
            holidayRequestId = holidayId, sickFrom, sickTo, documentationReceived = documentation, week6SpecialCase,
            note = "Doctor's note from 4 March",
        });

    private static async Task<HolidayObstacleJson> Read(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<HolidayObstacleJson>(TestData.Json))!;
    }

    [Fact]
    public async Task IllBeforeStart_ReturnsEverySickHolidayDay()
    {
        var employee = await NewEmployee();
        var holiday = await PastApprovedHoliday(employee);

        // Ill from the Saturday before until Wednesday: Monday–Wednesday of the holiday, no documentation needed.
        var obstacle = await Read(await Register(holiday, Start.AddDays(-2), Start.AddDays(2), documentation: false));

        Assert.Equal("IllBeforeStart", obstacle.Kind);
        Assert.Equal(0, obstacle.WaitingDays);
        Assert.Equal(22.5m, obstacle.ReturnedHours);
        Assert.Equal(22.5m, await ReturnedInLedger(employee));
    }

    [Fact]
    public async Task IllDuring_FirstFiveSickDaysOfTheHolidayYearAreNotReplaced()
    {
        var employee = await NewEmployee();
        var holiday = await PastApprovedHoliday(employee);

        // Tuesday 3 – Friday 13 March = 9 working days: 5 waiting days, then Tue 10 – Fri 13 (7.5 × 3 + 7) come back.
        var first = await Read(await Register(holiday, Start.AddDays(1), End));
        Assert.Equal("IllDuring", first.Kind);
        Assert.Equal(5, first.WaitingDays);
        Assert.Equal(29.5m, first.ReturnedHours);
        Assert.Equal(new[] { false, false, false, false, false, true, true, true, true }, first.Days.Select(d => d.Replaced));

        // Another holiday later in the same holiday year: the waiting days are used up, the first sick day comes back.
        var later = await PastApprovedHoliday(employee, start: new DateOnly(2026, 4, 20), end: new DateOnly(2026, 4, 24), hours: 37m);
        var second = await Read(await Register(later, new DateOnly(2026, 4, 21), new DateOnly(2026, 4, 21)));
        Assert.Equal(0, second.WaitingDays);
        Assert.Equal(7.5m, second.ReturnedHours);

        Assert.Equal(37m, await ReturnedInLedger(employee));
        var history = await api.As("Accountant").GetFromJsonAsync<List<HolidayObstacleJson>>($"{Url}?employeeId={employee}", TestData.Json);
        Assert.Equal(2, history!.Count);
    }

    [Fact]
    public async Task IllDuring_WithoutDocumentation_Is400()
    {
        var holiday = await PastApprovedHoliday(await NewEmployee());

        var response = await Register(holiday, Start.AddDays(3), Start.AddDays(4), documentation: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("medical documentation", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Week6_OnlyInASpecialCase_AndWithoutWaitingDays()
    {
        var employee = await NewEmployee();
        var holiday = await PastApprovedHoliday(employee, "Week6", end: Start.AddDays(4), hours: 37m);

        Assert.Equal(HttpStatusCode.BadRequest, (await Register(holiday, Start.AddDays(1), Start.AddDays(2))).StatusCode);

        var obstacle = await Read(await Register(holiday, Start.AddDays(1), Start.AddDays(2), week6SpecialCase: true));
        Assert.Equal(15m, obstacle.ReturnedHours);
    }

    [Fact]
    public async Task OverlappingIllness_Is400()
    {
        var holiday = await PastApprovedHoliday(await NewEmployee());
        await Read(await Register(holiday, Start, Start.AddDays(2), documentation: false));

        Assert.Equal(HttpStatusCode.BadRequest, (await Register(holiday, Start.AddDays(2), Start.AddDays(3))).StatusCode);
    }

    [Fact]
    public async Task HolidayThatHasNotStarted_Is400()
    {
        var future = DateOnly.FromDateTime(DateTime.Now).AddMonths(2);
        var holiday = await PastApprovedHoliday(await NewEmployee(), start: future, end: future.AddDays(4), hours: 37m);

        Assert.Equal(HttpStatusCode.BadRequest, (await Register(holiday, future, future.AddDays(1))).StatusCode);
    }

    [Fact]
    public async Task Eligible_ListsStartedHoliday()
    {
        var employee = await NewEmployee();
        var today = DateOnly.FromDateTime(DateTime.Now);
        var recent = await PastApprovedHoliday(employee, start: today.AddDays(-10), end: today.AddDays(-6), hours: 37m);
        var future = await PastApprovedHoliday(employee, start: today.AddDays(30), end: today.AddDays(34), hours: 37m);

        var eligible = await api.As("Accountant").GetFromJsonAsync<List<ObstacleHolidayJson>>($"{Url}/eligible?employeeId={employee}", TestData.Json);

        Assert.Contains(eligible!, h => h.HolidayRequestId == recent);
        Assert.DoesNotContain(eligible!, h => h.HolidayRequestId == future);
    }

    [Fact]
    public async Task AsEmployee_Is403()
    {
        var holiday = await PastApprovedHoliday(await NewEmployee());

        Assert.Equal(HttpStatusCode.Forbidden, (await Register(holiday, Start, Start, role: "Employee")).StatusCode);
    }
}
