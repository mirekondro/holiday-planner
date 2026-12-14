using BE.Domain.Employees;
using BE.Domain.Holiday;
using BE.Domain.Rules;
using LinqToDB;
using LinqToDB.Async;

namespace BE.Infrastructure.Database;

public static class HolidayQueries
{
    public static async Task<Employment?> LoadEmploymentAsync(this AppDataConnection db, Guid employeeId)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId);
        if (employee is null)
            return null;

        var schedules = await db.WorkSchedules.Where(s => s.EmployeeId == employeeId).ToListAsync();
        var scheduleIds = schedules.Select(s => s.Id).ToList();
        var days = (await db.WorkScheduleDays.Where(d => scheduleIds.Contains(d.ScheduleId)).ToListAsync())
            .ToLookup(d => d.ScheduleId);

        var workSchedules = schedules
            .Select(s => WorkScheduleRules.ToWorkSchedule(s.ValidFrom, s.ValidTo,
                days[s.Id].Select(d => new ScheduleDay((DayOfWeek)d.Weekday, d.StartTime, d.EndTime))))
            .ToList();

        return new Employment(employee.EmploymentStart, employee.EmploymentEnd, workSchedules);
    }

    public static async Task<List<LedgerEntry>> LoadLedgerAsync(this AppDataConnection db, Guid employeeId)
    {
        var rows = await db.LedgerEntries.Where(e => e.EmployeeId == employeeId).ToListAsync();

        return rows
            .Select(e => new LedgerEntry(e.EmployeeId, Enum.Parse<HolidayAccount>(e.Account), e.EarningYear,
                e.EntryDate, Enum.Parse<LedgerEntryType>(e.Type), e.Hours))
            .ToList();
    }

    public static async Task<HashSet<DateOnly>> LoadDaysOffAsync(this AppDataConnection db, DateOnly from, DateOnly to)
    {
        var days = await db.DaysOff.Where(d => d.Day >= from && d.Day <= to).Select(d => d.Day).ToListAsync();
        return days.ToHashSet();
    }

    public static async Task<List<RuleValue>> LoadRuleValuesAsync(this AppDataConnection db)
    {
        var rows = await db.RuleParameters.ToListAsync();
        return rows.Select(r => new RuleValue(Enum.Parse<RuleKey>(r.Name), r.Value, r.ValidFrom)).ToList();
    }

    public static async Task<AccrualRules> LoadAccrualRulesAsync(this AppDataConnection db) =>
        RuleBook.Accrual(await db.LoadRuleValuesAsync());

    public static async Task<HolidayRequestRules> LoadRequestRulesAsync(this AppDataConnection db, DateOnly date) =>
        RuleBook.Requests(await db.LoadRuleValuesAsync(), date);
}