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
    public int QuantityInStorage { get; private set; }
    public Money SellPrice { get; }

    public ProductNote? Note { get; }
    public DateOnly? LastRestock { get; private set; }
    public DateOnly? NextRestock { get; }

    // Soft delete: not null = archived (hidden from lists, refused on new invoice lines, still amendable). UTC.
    public DateTime? ArchivedAt { get; }

    // REVIEW (added 2026-11-27): the row version (Postgres xmin), set by the database on every change. It's on the
    // aggregate so the product list can hand it to an invoice draft, which sends it back to prove what it saw.
    public uint Version { get; }

    private Product(
        ProductId id,
        ProductName name,
        int quantityInStorage,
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

    // A movement moves at least one unit: a negative sale would add stock, a zero purchase would mark a restock where
    // nothing arrived. Checked here, not trusted from callers (invoice lines check it too; a stock adjustment won't).
    private static Result ValidQuantity(int quantity)
    {
        if (quantity < 1)
        {
            return new Rejected(ProductErrors.Quantity.NotPositive);
        }
        return new Success();
    }

    // A sale may oversell: the result may go negative (overselling is legal), the input may not.
    public Result RecordSale(int quantity)
    {
        if (ValidQuantity(quantity).Under(nameof(quantity)) is Failure failure)
        {
            return failure;
        }

        QuantityInStorage -= quantity;
        return new Success();
    }

    // today = the day it's entered, which is when the supplies typically reach the shelf (the user, 2026-11-28);
    // it also never moves LastRestock backwards when an older purchase is entered late.
    public Result RecordPurchase(int quantity, DateOnly today)
    {
        if (ValidQuantity(quantity).Under(nameof(quantity)) is Failure failure)
        {
            return failure;
        }

        QuantityInStorage += quantity;
        LastRestock = today;
        return new Success();
    }

    public static Result<Product> Create(
        ProductName name,
        int quantityInStorage,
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
