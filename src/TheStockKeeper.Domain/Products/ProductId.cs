using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Products;

public sealed record ProductId : IReconstitutable<ProductId, Guid>
{
    public Guid Value { get; }

    private ProductId()
    {
        Value = Guid.NewGuid();
    }

    public static ProductId FromStorage(Guid id)
    {
        return new ProductId(id);
    }

    private ProductId(Guid id)
    {
        Value = id;
    }

    public static ProductId New()
    {
        return new ProductId();
    }

    public static Result<ProductId> From(Guid id)
    {
        // rule: not empty
        if (id == Guid.Empty)
        {
            return new Rejected(ProductErrors.Id.Empty);
        }

        return new Success<ProductId>(new ProductId(id));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
