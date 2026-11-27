using Microsoft.EntityFrameworkCore;
using TheStockKeeper.Application.Products;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Infrastructure.Persistence.Queries;

internal sealed class ProductQueries(StockKeeperContext db) : IProductQueries
{
    public async Task<IReadOnlyCollection<ProductSummary>> List(
        int skip,
        int take,
        CancellationToken ct
    )
    {
        return (
            await db.Set<Product>()
                // Archived products are hidden from lists (they stay loadable by ID, for amendments).
                .Where(p => p.ArchivedAt == null)
                // The ID breaks ties between equal names, so paging never repeats or skips a row.
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Id)
                .Skip(skip)
                .Take(take)
                .ProjectTo<Product, ProductSummary>()
                .ToListAsync(ct)
        ).AsReadOnly();
    }
}
