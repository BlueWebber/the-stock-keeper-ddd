using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Products;

public sealed record ProductName : IReconstitutable<ProductName, string>
{
    public const int MaxTrimmedLength = 80;
    public string Name { get; }

    private ProductName(string name)
    {
        Name = name;
    }

    public static ProductName FromStorage(string name)
    {
        return new ProductName(name);
    }

    public static Result<ProductName> Create(string name)
    {
        // rule: not empty
        if (string.IsNullOrWhiteSpace(name))
        {
            return new Rejected(ProductErrors.Name.Required);
        }

        var stripped = name.Trim();

        // rule: max length
        if (stripped.Length > MaxTrimmedLength)
        {
            return new Rejected(ProductErrors.Name.TooLong);
        }

        return new Success<ProductName>(new ProductName(stripped));
    }
}
