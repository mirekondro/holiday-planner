using System.ComponentModel.DataAnnotations;
using BE.Domain.Holiday;

namespace BE.Api.Contracts;

/// <param name="SickFrom">First sick day. On or before the first holiday day = ill before the holiday started.</param>
/// <param name="DocumentationReceived">Medical documentation received – required when the illness began during the holiday.</param>
/// <param name="Week6SpecialCase">Confirms a special case that allows suspending a 6th-week holiday.</param>
public record HolidayObstacleRequest(
    [Required] Guid? HolidayRequestId,
    [Required] DateOnly? SickFrom,
    [Required] DateOnly? SickTo,
    bool DocumentationReceived,
    bool Week6SpecialCase,
    [MaxLength(500)] string? Note);

/// <summary>Approved holiday that has started – illness can be registered for it.</summary>
public record ObstacleHolidayDto(
    Guid HolidayRequestId,
    HolidayAccount Account,
    DateOnly From,
    DateOnly To,
    decimal Hours,
    bool IsMainHoliday);

/// <param name="Replaced">True = the hours went back to the balance; false = one of the 5 waiting days.</param>
public record HolidayObstacleDayDto(DateOnly Date, decimal Hours, bool Replaced);

public record HolidayObstacleDto(
    Guid Id,
    Guid HolidayRequestId,
    Guid EmployeeId,
    HolidayAccount Account,
    DateOnly HolidayFrom,
    DateOnly HolidayTo,
    HolidayObstacleKind Kind,
    DateOnly SickFrom,
    DateOnly SickTo,
    bool DocumentationReceived,
    int WaitingDays,
    decimal ReturnedHours,
    string? Note,
    List<HolidayObstacleDayDto> Days,
    DateTimeOffset RegisteredAt);
