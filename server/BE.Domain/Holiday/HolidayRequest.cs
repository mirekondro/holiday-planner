namespace BE.Domain.Holiday;

public record HolidayRequest (
    HolidayAccount Account,
    DateOnly From,
    DateOnly To,
    DateOnly RequestedOn,
    bool IsMainHoliday
    );