using Microsoft.AspNetCore.Mvc;
using TheStockKeeper.Api.Contracts;
using TheStockKeeper.Api.Errors;
using TheStockKeeper.Application.People;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Api.Controllers;

[ApiController]
[Route("people")]
public sealed class PeopleController(
    GetPeopleHandler getPeople,
    RegisterPersonHandler registerPerson
) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] GetPeopleRequest request,
        CancellationToken ct
    )
    {
        var result = await getPeople.HandleAsync(
            new GetPeopleQuery { Role = request.Role, Page = request.Page },
            ct
        );
        if (result is not Success<IReadOnlyCollection<PersonSummary>> { Content: var people })
        {
            return result.ToProblem(this);
        }

        return Ok(people.Select(PersonSummaryResponse.From));
    }

    [HttpPost]
    public async Task<IActionResult> Register(
        [FromBody] RegisterPersonRequest request,
        CancellationToken ct
    )
    {
        var result = await registerPerson.HandleAsync(
            new RegisterPersonCommand
            {
                Name = request.Name,
                Email = request.Email,
                Phone = request.Phone,
                Note = request.Note,
                Role = request.Role,
            },
            ct
        );

        if (result is not Success<PersonSummary> { Content: var person })
        {
            return result.ToProblem(this);
        }

        // 201 with the new row, so the table can insert it without refetching. No Location header yet: point it at
        // GET people/{id} once that endpoint exists (CreatedAtAction(nameof(Get), new { id = …Id }, …)).
        return Created((string?)null, PersonSummaryResponse.From(person));
    }
}
