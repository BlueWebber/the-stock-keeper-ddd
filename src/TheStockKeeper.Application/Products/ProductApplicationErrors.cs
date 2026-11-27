using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Application.Products;

public static class ProductApplicationErrors
{
    public static readonly Reason PageLessThanOne = new("page.lessThanOne");
}
