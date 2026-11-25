using Microsoft.EntityFrameworkCore;
using TheStockKeeper.Application.Common;
using TheStockKeeper.Application.People;
using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.People;

namespace TheStockKeeper.Infrastructure.Persistence.Repositories;

internal sealed class PersonRepository(StockKeeperContext db) : IPersonRepository
{
    public async Task<Result<Person>> FindByIdAsync(PersonId id, CancellationToken ct)
    {
        var person = await db.Set<Person>().FirstOrDefaultAsync(p => p.Id == id, ct);
        return person is null
            ? new NotFound(PersistenceErrors.PersonNotFound)
            : new Success<Person>(person);
    }

    // No I/O: stages the insert; the unit of work's SaveChangesAsync writes it.
    public void Add(Person person)
    {
        db.Set<Person>().Add(person);
    }
}
