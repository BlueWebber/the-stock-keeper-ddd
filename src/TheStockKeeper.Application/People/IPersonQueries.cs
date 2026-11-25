using TheStockKeeper.Domain.People;

namespace TheStockKeeper.Application.People;

public interface IPersonQueries
{
    Task<IReadOnlyCollection<PersonSummary>> ListByRole(
        PersonRole role,
        int skip,
        int take,
        CancellationToken ct
    );
}
