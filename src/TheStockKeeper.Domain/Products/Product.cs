using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Products;

/*
name
quantity
buy price
sell price
note
last restock date
next restock date
*/
public sealed class Product : AggregateRoot<ProductId>
{
    public ProductName Name { get; }
    public int QuantityInStorage { get; }
    public Money BuyPrice { get; }
    public Money SellPrice { get; }

    public ProductNote? Note { get; }
    public DateOnly? LastRestock { get; }
    public DateOnly? NextRestock { get; }

    // Soft delete: not null = archived (hidden from lists, refused on new invoice lines, still amendable). UTC.
    public DateTime? ArchivedAt { get; }

    private Product(
        ProductId id,
        ProductName name,
        int quantityInStorage,
        Money buyPrice,
        Money sellPrice,
        ProductNote? note,
        DateOnly? lastRestock,
        DateOnly? nextRestock,
        DateTime? archivedAt
    )
        : base(id)
    {
        Name = name;
        QuantityInStorage = quantityInStorage;
        BuyPrice = buyPrice;
        SellPrice = sellPrice;
        Note = note;
        LastRestock = lastRestock;
        NextRestock = nextRestock;
        ArchivedAt = archivedAt;
    }

    private static Result ValidNextRestock(DateOnly today, DateOnly? nextRestock)
    {
        if (nextRestock is not null && nextRestock < today)
        {
            return new Rejected(ProductErrors.NextRestock.InThePast);
        }
        return new Success();
    }

    private static Result ValidStartingQuantity(int quantityInStorage)
    {
        if (quantityInStorage < 0)
        {
            return new Rejected(ProductErrors.QuantityInStorage.Negative);
        }
        return new Success();
    }

    public static Result<Product> Create(
        ProductName name,
        int quantityInStorage,
        Money buyPrice,
        Money sellPrice,
        ProductNote? note,
        DateOnly today,
        DateOnly? nextRestock
    )
    {
        var parsed = Result.Collect(
            ValidNextRestock(today, nextRestock).Under(nameof(nextRestock)),
            ValidStartingQuantity(quantityInStorage).Under(nameof(quantityInStorage))
        );

        if (parsed is Failure failure)
        {
            return failure;
        }

        var product = new Product(
            ProductId.New(),
            name,
            quantityInStorage,
            buyPrice,
            sellPrice,
            note,
            // restocked means it holds something: a product added with none has never been restocked
            quantityInStorage > 0
                ? today
                : null,
            nextRestock,
            // a new product isn't archived
            archivedAt: null
        );
        return new Success<Product>(product);
    }
}
