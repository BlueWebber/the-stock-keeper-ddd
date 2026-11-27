using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Application.Products;

public interface IProductRepository
{
    Task<Result<Product>> FindByIdAsync(ProductId id, CancellationToken ct);
    void Add(Product product);

    // One query for several products; IDs that don't exist are simply absent from the result.
    Task<IReadOnlyDictionary<ProductId, Product>> FindByIdsAsync(
        IReadOnlyCollection<ProductId> ids,
        CancellationToken ct
    );
}
