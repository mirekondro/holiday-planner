using System.ComponentModel.DataAnnotations;
using BE.Domain.Holiday;

namespace BE.Api.Contracts;

/// <param name="ForceMajeure">Confirms a force-majeure-like situation – required to cancel a 6th-week holiday.</param>
/// <param name="LossNote">The employee's financial loss the employer covers, e.g. "Cancelled flight to Spain". No amounts – payroll handles money.</param>
public record EmployerCancellationRequest(
    [Required] Guid? HolidayRequestId,
    [Required, MaxLength(500)] string Reason,
    [MaxLength(500)] string? LossNote,
    bool ForceMajeure);

public record CancellableHolidayDto(
    Guid HolidayRequestId,
    HolidayAccount Account,
    DateOnly From,
    DateOnly To,
    decimal Hours,
    bool IsMainHoliday);

public record EmployerCancellationDto(
    Guid CancellationId,
    Guid HolidayRequestId,
    Guid EmployeeId,
    HolidayAccount Account,
    DateOnly From,
    DateOnly To,
    decimal ReturnedHours,
    string Reason,
    string? LossNote,
    DateTimeOffset CancelledAt);
