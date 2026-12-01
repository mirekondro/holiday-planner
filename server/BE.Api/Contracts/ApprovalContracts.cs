using System.ComponentModel.DataAnnotations;

namespace BE.Api.Contracts;

public record RequestForApprovalDto(HolidayRequestDto Request, string EmployeeName, decimal AvailableHours);

public record DecideRequestBody([MaxLength(500)] string? Comment);