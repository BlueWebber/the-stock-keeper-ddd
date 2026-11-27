using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Application.Products;

public sealed record GetProductsQuery
{
    public required int Page { get; init; }
}

public sealed class GetProductsHandler(IProductQueries productQueries)
{
    public const int EntriesPerPage = 20;

    public async Task<Result<IReadOnlyCollection<ProductSummary>>> HandleAsync(
        GetProductsQuery query,
        CancellationToken ct
    )
    {
        if (query.Page < 1)
        {
            return new Rejected(ProductApplicationErrors.PageLessThanOne).Under(
                nameof(GetProductsQuery.Page)
            );
        }

        return new Success<IReadOnlyCollection<ProductSummary>>(
            // Pages are one-based: page 1 skips nothing.
            await productQueries.List((query.Page - 1) * EntriesPerPage, EntriesPerPage, ct)
        );
    }
}
