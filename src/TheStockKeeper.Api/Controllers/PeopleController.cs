using Microsoft.AspNetCore.Mvc;
using TheStockKeeper.Api.Contracts;
using TheStockKeeper.Api.Errors;
using TheStockKeeper.Application.People;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Api.Controllers;

[ApiController]
[Route("people")]
public sealed class PeopleController(GetPeopleHandler getPeople) : ControllerBase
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
}
