using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.People;

namespace TheStockKeeper.Application.People;

public sealed record GetPeopleQuery
{
    public required string Role { get; init; }
    public required int Page { get; init; }
}

public sealed class GetPeopleHandler(IPersonQueries personQueries)
{
    public const int EntriesPerPage = 20;

    public async Task<Result<IReadOnlyCollection<PersonSummary>>> HandleAsync(
        GetPeopleQuery query,
        CancellationToken ct
    )
    {
        Result pagesParsed =
            query.Page < 1 ? new Rejected(PeopleApplicationErrors.PageLessThanOne) : new Success();

        pagesParsed = pagesParsed.Under(nameof(GetPeopleQuery.Page));

        var collected = Result.Collect(
            pagesParsed,
            PersonRole.From(query.Role).Under(nameof(GetPeopleQuery.Role))
        );

        if (collected is not Success parseSuccess)
        {
            return collected.GetFailure();
        }

        var role = parseSuccess.GetResult<PersonRole>(nameof(GetPeopleQuery.Role));

        return new Success<IReadOnlyCollection<PersonSummary>>(
            // Pages are one-based: page 1 skips nothing.
            await personQueries.ListByRole(
                role,
                (query.Page - 1) * EntriesPerPage,
                EntriesPerPage,
                ct
            )
        );
    }
}
