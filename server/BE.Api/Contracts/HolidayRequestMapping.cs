using BE.Domain.Holiday;
using BE.Infrastructure.Entities;

namespace BE.Api.Contracts;

public static class HolidayRequestMapping
{
    public static HolidayRequestDto ToDto(RequestEntity r) =>
        new(r.Id, r.EmployeeId, Enum.Parse<RequestType>(r.Type), Enum.Parse<HolidayAccount>(r.Account),
            r.StartDate, r.EndDate, r.Hours, r.IsMainHoliday, Enum.Parse<RequestStatus>(r.Status),
            r.CreatedAt, r.DecidedAt, r.Comment, r.RelatedRequestId, r.EarningYear);
}