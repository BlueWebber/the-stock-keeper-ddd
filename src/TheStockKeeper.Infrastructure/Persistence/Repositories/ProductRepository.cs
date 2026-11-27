using Microsoft.EntityFrameworkCore;
using TheStockKeeper.Application.Common;
using TheStockKeeper.Application.Products;
using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Infrastructure.Persistence.Repositories;

internal sealed class ProductRepository(StockKeeperContext db) : IProductRepository
{
    public async Task<Result<Product>> FindByIdAsync(ProductId id, CancellationToken ct)
    {
        var product = await db.Set<Product>().FirstOrDefaultAsync(p => p.Id == id, ct);
        return product is null
            ? new NotFound(PersistenceErrors.ProductNotFound)
            : new Success<Product>(product);
    }

    public async Task<IReadOnlyDictionary<ProductId, Product>> FindByIdsAsync(
        IReadOnlyCollection<ProductId> ids,
        CancellationToken ct
    )
    {
        var products = await db.Set<Product>().Where(p => ids.Contains(p.Id)).ToListAsync(ct);
        return products.ToDictionary(p => p.Id);
    }

    // No I/O: stages the insert; the unit of work's SaveChangesAsync writes it.
    public void Add(Product product)
    {
        db.Set<Product>().Add(product);
    }
}
