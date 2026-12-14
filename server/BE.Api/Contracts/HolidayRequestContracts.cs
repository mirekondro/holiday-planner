using System.ComponentModel.DataAnnotations;
using BE.Domain.Holiday;

namespace BE.Api.Contracts;

public record CreateHolidayRequestRequest(
    [Required] HolidayAccount? Account,
    [Required] DateOnly? From,
    [Required] DateOnly? To,
    bool IsMainHoliday);

public record HolidayRequestDto(
    Guid Id,
    Guid EmployeeId,
    RequestType Type,
    HolidayAccount Account,
    DateOnly? From,
    DateOnly? To,
    decimal Hours,
    bool IsMainHoliday,
    RequestStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt,
    string? Comment,
    Guid? RelatedRequestId,
    int? EarningYear);

public record CreateTransferRequest(
    [Required] HolidayAccount? Account,
    [Required, Range(0.01, 1000)] decimal? Hours);

public record HolidayCostDayDto(DateOnly Date, decimal Hours);

public record HolidayRequestPreviewDto(
    decimal TotalHours,
    List<HolidayCostDayDto> Days,
    List<HolidayRequestError> Errors);