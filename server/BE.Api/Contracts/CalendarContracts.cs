using BE.Domain.Holiday;

namespace BE.Api.Contracts;

/// <summary>
/// One planned holiday in the shared calendar. Deliberately minimal: who is away when, and whether it is
/// approved yet – no hours, comments or balances, because every employee can see this.
/// </summary>
public record CalendarAbsenceDto(
    Guid RequestId,
    Guid EmployeeId,
    DateOnly From,
    DateOnly To,
    HolidayAccount Account,
    RequestStatus Status);
