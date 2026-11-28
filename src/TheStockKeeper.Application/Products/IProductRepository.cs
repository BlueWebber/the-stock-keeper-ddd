using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Application.Products;

public interface IProductRepository
{
    Task<Result<Product>> FindByIdAsync(ProductId id, CancellationToken ct);
    void Add(Product product);

    // Optimistic concurrency against a version the caller saw earlier (e.g. an invoice draft): the next save writes
    // the product only if it's still at that version, otherwise the save fails with a Conflict. No I/O.
    void ExpectVersion(Product product, uint version);

    // One query for several products; IDs that don't exist are simply absent from the result.
    Task<IReadOnlyDictionary<ProductId, Product>> FindByIdsAsync(
        IReadOnlyCollection<ProductId> ids,
        CancellationToken ct
    );
}
