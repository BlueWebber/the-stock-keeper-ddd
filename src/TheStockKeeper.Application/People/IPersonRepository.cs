using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.People;

namespace TheStockKeeper.Application.People;

public interface IPersonRepository
{
    Task<Result<Person>> FindByIdAsync(PersonId id, CancellationToken ct);
    void Add(Person person);
}
