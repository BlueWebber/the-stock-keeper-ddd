using Microsoft.EntityFrameworkCore;
using TheStockKeeper.Application.People;
using TheStockKeeper.Domain.People;

namespace TheStockKeeper.Infrastructure.Persistence.Queries;

internal sealed class PersonQueries(StockKeeperContext db) : IPersonQueries
{
    public async Task<IReadOnlyCollection<PersonSummary>> ListByRole(
        PersonRole role,
        int skip,
        int take,
        CancellationToken ct
    )
    {
        return (
            await db.Set<Person>()
                .Where(p => p.Role == role)
                // The ID breaks ties between equal names, so paging never repeats or skips a row.
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Id)
                .Skip(skip)
                .Take(take)
                .Select(p => new PersonSummary
                {
                    Id = p.Id,
                    Name = p.Name,
                    Email = p.Email,
                    Phone = p.Phone,
                    Note = p.Note,
                })
                .ToListAsync(ct)
        ).AsReadOnly();
    }
}
