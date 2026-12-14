using BE.Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Data;

namespace BE.Infrastructure.Database;

public class AppDataConnection(DataOptions<AppDataConnection> options) : DataConnection(options.Options)
{
    public ITable<EmployeeEntity> Employees => this.GetTable<EmployeeEntity>();
    public ITable<AppUserEntity> Users => this.GetTable<AppUserEntity>();
    public ITable<WorkScheduleEntity> WorkSchedules => this.GetTable<WorkScheduleEntity>();
    public ITable<WorkScheduleDayEntity> WorkScheduleDays => this.GetTable<WorkScheduleDayEntity>();
    public ITable<CalendarDayOffEntity> DaysOff => this.GetTable<CalendarDayOffEntity>();
    public ITable<RequestEntity> Requests => this.GetTable<RequestEntity>();
    public ITable<LedgerEntryEntity> LedgerEntries => this.GetTable<LedgerEntryEntity>();
    public ITable<HolidayObstacleEntity> HolidayObstacles => this.GetTable<HolidayObstacleEntity>();
    public ITable<HolidayObstacleDayEntity> HolidayObstacleDays => this.GetTable<HolidayObstacleDayEntity>();
    public ITable<RuleParameterEntity> RuleParameters => this.GetTable<RuleParameterEntity>();
}