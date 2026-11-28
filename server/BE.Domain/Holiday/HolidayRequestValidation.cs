namespace BE.Domain.Holiday;

public record HolidayRequestValidation(IReadOnlyList<HolidayRequestError> Errors, HolidayCost? Cost)
{
    public bool IsValid => Errors.Count == 0;
}