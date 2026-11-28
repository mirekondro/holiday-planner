using System.ComponentModel.DataAnnotations;
using BE.Domain.Calendar;

namespace BE.Api.Contracts;

public record DayOffDto(Guid Id, DateOnly Day, string Name, DayOffType Type);

public record CreateDayOffRequest(
    [Required] DateOnly? Day,
    [Required, MaxLength(100)] string Name,
    [Required] DayOffType? Type);

/// <param name="IncludeCompanyDays">Also add Business Esbjerg's company days off (24 and 31 December).</param>
public record ImportDanishHolidaysRequest(bool IncludeCompanyDays = true);
