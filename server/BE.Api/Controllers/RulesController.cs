using BE.Api.Auth;
using BE.Api.Contracts;
using BE.Domain.Rules;
using BE.Infrastructure.Database;
using BE.Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BE.Api.Controllers;

[ApiController]
[Route("api/rules")]
public class RulesController(AppDataConnection db, TimeProvider time) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<RuleDto>>(StatusCodes.Status200OK)]
    public async Task<List<RuleDto>> GetAll()
    {
        var rows = await db.RuleParameters.OrderBy(r => r.ValidFrom).ToListAsync();
        var values = rows.Select(r => new RuleValue(Enum.Parse<RuleKey>(r.Name), r.Value, r.ValidFrom)).ToList();
        var today = Today();

        return Enum.GetValues<RuleKey>()
            .Select(key => new RuleDto(key,
                RuleBook.ValueOn(values, key, today),
                RuleBook.Defaults[key],
                rows.Where(r => r.Name == key.ToString())
                    .Select(r => new RuleChangeDto(r.Id, r.Value, r.ValidFrom))
                    .ToList()))
            .ToList();
    }

    [HttpPost]
    [Authorize(Policy = Policies.SystemOwner)]
    [ProducesResponseType<RuleChangeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RuleChangeDto>> Add(AddRuleValueRequest body)
    {
        var key = body.Key!.Value;
        var value = body.Value!.Value;
        var validFrom = body.ValidFrom!.Value;

        var errors = RuleBook.Validate(key, value, validFrom, Today());
        if (errors.Count > 0)
        {
            foreach (var error in errors)
                ModelState.AddModelError("rule", error.ToString());
            return ValidationProblem(ModelState);
        }

        var name = key.ToString();
        if (await db.RuleParameters.AnyAsync(r => r.Name == name && r.ValidFrom == validFrom))
            return Conflict(new ProblemDetails { Title = "This rule already has a value starting on that date." });

        var entity = new RuleParameterEntity
        {
            Id = Guid.NewGuid(),
            Name = name,
            Value = value,
            ValidFrom = validFrom,
            CreatedBy = CurrentUserId(),
            CreatedAt = time.GetUtcNow(),
        };
        await db.InsertAsync(entity);

        return CreatedAtAction(nameof(GetAll), new RuleChangeDto(entity.Id, entity.Value, entity.ValidFrom));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.SystemOwner)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Remove(Guid id)
    {
        var row = await db.RuleParameters.FirstOrDefaultAsync(r => r.Id == id);
        if (row is null)
            return NotFound();

        if (row.ValidFrom <= Today())
            return Conflict(new ProblemDetails { Title = "A value that is already in effect cannot be removed." });

        await db.RuleParameters.Where(r => r.Id == id).DeleteAsync();
        return NoContent();
    }

    private Guid? CurrentUserId() =>
        Guid.TryParse(User.FindFirst(AuthClaims.UserId)?.Value, out var id) ? id : null;

    private DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);
}
