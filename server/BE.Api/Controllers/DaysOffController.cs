using BE.Api.Auth;
using BE.Api.Contracts;
using BE.Domain.Calendar;
using BE.Infrastructure.Database;
using BE.Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BE.Api.Controllers;

/// <summary>
/// Public holidays and company days off. Any logged-in user can read them (the calendar shows them);
/// only the system owner can change them.
/// </summary>
[ApiController]
[Route("api/days-off")]
public class DaysOffController(AppDataConnection db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<DayOffDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<DayOffDto>>> GetAll([FromQuery] int year)
    {
        if (year is < 2000 or > 2100)
        {
            ModelState.AddModelError(nameof(year), "Year must be between 2000 and 2100.");
            return ValidationProblem(ModelState);
        }

        var first = new DateOnly(year, 1, 1);
        var last = new DateOnly(year, 12, 31);
        var days = await db.DaysOff.Where(d => d.Day >= first && d.Day <= last).OrderBy(d => d.Day).ToListAsync();
        return days.Select(ToDto).ToList();
    }

    [HttpPost]
    [Authorize(Policy = Policies.SystemOwner)]
    [ProducesResponseType<DayOffDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DayOffDto>> Create(CreateDayOffRequest request)
    {
        var day = request.Day!.Value; // [Required] already rejected null with 400
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            ModelState.AddModelError(nameof(request.Name), "Give the day a name.");
            return ValidationProblem(ModelState);
        }
        if (await db.DaysOff.AnyAsync(d => d.Day == day))
            return Conflict(new ProblemDetails { Title = $"{day:yyyy-MM-dd} is already a day off." });

        var entity = new CalendarDayOffEntity
        {
            Id = Guid.NewGuid(),
            Day = day,
            Name = request.Name.Trim(),
            Type = request.Type!.Value.ToString(),
        };
        await db.InsertAsync(entity);
        return Created($"/api/days-off/{entity.Id}", ToDto(entity));
    }

    /// <summary>Adds the Danish public holidays of a year (and optionally the company days). Days already there are skipped.</summary>
    [HttpPost("import-danish/{year:int}")]
    [Authorize(Policy = Policies.SystemOwner)]
    [ProducesResponseType<List<DayOffDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DayOffDto>>> ImportDanish(int year, ImportDanishHolidaysRequest request)
    {
        if (year is < 2000 or > 2100)
        {
            ModelState.AddModelError(nameof(year), "Year must be between 2000 and 2100.");
            return ValidationProblem(ModelState);
        }

        var wanted = DanishPublicHolidays.For(year).ToList();
        if (request.IncludeCompanyDays)
            wanted.AddRange(DanishPublicHolidays.BusinessEsbjergCompanyDays(year));

        var dates = wanted.Select(d => d.Day).ToList();
        var existing = (await db.DaysOff.Where(d => dates.Contains(d.Day)).Select(d => d.Day).ToListAsync()).ToHashSet();

        var added = new List<CalendarDayOffEntity>();
        foreach (var day in wanted.Where(d => !existing.Contains(d.Day)))
        {
            var entity = new CalendarDayOffEntity { Id = Guid.NewGuid(), Day = day.Day, Name = day.Name, Type = day.Type.ToString() };
            await db.InsertAsync(entity);
            added.Add(entity);
        }

        return added.OrderBy(d => d.Day).Select(ToDto).ToList();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.SystemOwner)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deleted = await db.DaysOff.Where(d => d.Id == id).DeleteAsync();
        if (deleted == 0) return NotFound();
        return NoContent();
    }

    private static DayOffDto ToDto(CalendarDayOffEntity d) => new(d.Id, d.Day, d.Name, Enum.Parse<DayOffType>(d.Type));
}
