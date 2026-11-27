namespace TheStockKeeper.Application.Products;

public interface IProductQueries
{
    Task<IReadOnlyCollection<ProductSummary>> List(int skip, int take, CancellationToken ct);
}
