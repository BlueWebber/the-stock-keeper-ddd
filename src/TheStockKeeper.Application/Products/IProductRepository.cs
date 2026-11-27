using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Application.Products;

public interface IProductRepository
{
    Task<Result<Product>> FindByIdAsync(ProductId id, CancellationToken ct);
    void Add(Product product);
}
