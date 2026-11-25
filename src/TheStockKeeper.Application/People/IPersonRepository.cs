using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.People;

namespace TheStockKeeper.Application.People;
public interface IPersonRepository
{
    public Task<Person?> FindByIdAsync(PersonId id, CancellationToken ct);
    public Task<Person> AddAsync(Person person);
}