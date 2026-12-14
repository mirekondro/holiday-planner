using BE.Domain.Holiday;

namespace BE.Api.Contracts;

public record SettlementItemDto(HolidayAccount Account, int EarningYear, SettlementKind Kind, SettlementReason Reason,
    decimal Hours);

public record SettlementDto(Guid EmployeeId, DateOnly On, DateOnly? EmploymentEnd, List<SettlementItemDto> Items);
