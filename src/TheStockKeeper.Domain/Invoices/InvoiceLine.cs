using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Domain.Invoices;

/*
    InvoiceLine:
    InvoiceId: foreign key, parent delete disallowed
    LineNumber: sequential per invoice
    Primary key: (InvoiceId, LineNumber)
    ItemId: product foreign key, delete restricted (products are archived); unique per invoice (one item = one line)
    Quantity: int, > 0
    UnitPrice: Money; sale: the product's SellPrice (checked against the version the draft saw);
               purchase: entered from the supplier's invoice
    Discount: Money ≥ 0, the amount entered at the counter (stacked discounts summed by the frontend), stored as entered
    TaxRate: entered, stored
    Gross: UnitPrice × Quantity
    Net: max(0, Gross − Discount)
    Tax: Net × TaxRate, rounded to 2 places, MidpointRounding.AwayFromZero
    Total: Net + Tax
    Gross, Net, Tax, Total: all stored, frozen at issue
    Snapshot: JSONB {ItemName}
*/

public sealed class InvoiceLine : Entity<InvoiceLineId>
{
    public InvoiceId ParentId { get; }
    public int LineNumber { get; }
    public ProductId ProductId { get; }
    public int Quantity { get; }
    public Money UnitPrice { get; }
    public Money Discount { get; }
    public decimal TaxRate { get; }
    public Money Gross { get; }
    public Money Net { get; }
    public Money Tax { get; }
    public Money Total { get; }
    public InvoiceLineSnapshot Snapshot { get; }

    // For EF only: a JSON complex type (the snapshot) can't be bound through a constructor, so EF calls this one and
    // sets it afterwards.
    private InvoiceLine(
        InvoiceLineId id,
        InvoiceId parentId,
        int lineNumber,
        ProductId productId,
        int quantity,
        Money unitPrice,
        Money discount,
        decimal taxRate,
        Money gross,
        Money net,
        Money tax,
        Money total
    )
        : base(id)
    {
        ParentId = parentId;
        LineNumber = lineNumber;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Discount = discount;
        TaxRate = taxRate;
        Gross = gross;
        Net = net;
        Tax = tax;
        Total = total;
        Snapshot = null!;
    }

    private InvoiceLine(
        InvoiceLineId id,
        InvoiceId parentId,
        int lineNumber,
        ProductId productId,
        int quantity,
        Money unitPrice,
        Money discount,
        decimal taxRate,
        Money gross,
        Money net,
        Money tax,
        Money total,
        InvoiceLineSnapshot snapshot
    )
        : base(id)
    {
        ParentId = parentId;
        LineNumber = lineNumber;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Discount = discount;
        TaxRate = taxRate;
        Gross = gross;
        Net = net;
        Tax = tax;
        Total = total;
        Snapshot = snapshot;
    }

    // Line numbers are the printed Sno: 1, 2, 3, ... The caller assigns them, so zero or a negative is its bug.
    private static void GuardLineNumber(int lineNumber)
    {
        if (lineNumber < 1)
        {
            throw new ArgumentException(
                $"Line numbers start at 1; got {lineNumber}.",
                nameof(lineNumber)
            );
        }
    }

    // An invoice line sells or buys something: at least one unit.
    private static Result ValidQuantity(int quantity)
    {
        if (quantity < 1)
        {
            return new Rejected(InvoiceErrors.Quantity.NotPositive);
        }
        return new Success();
    }

    // A fraction: 0.14 is 14%.
    private static Result ValidTaxRate(decimal taxRate)
    {
        if (taxRate < MinTaxRate || taxRate > MaxTaxRate)
        {
            return new Rejected(InvoiceErrors.TaxRate.OutOfRange);
        }
        return new Success();
    }

    // Archived products stay amendable on old invoices, but can't go on new lines.
    private static Result NotArchived(Product product)
    {
        if (product.ArchivedAt is not null)
        {
            return new Rejected(InvoiceErrors.Product.Archived);
        }
        return new Success();
    }

    public const decimal MinTaxRate = 0m;
    public const decimal MaxTaxRate = 1m;

    // A sale line sells at the product's current sell price.
    public static Result<InvoiceLine> CreateSale(
        InvoiceId parentId,
        int lineNumber,
        int quantity,
        Money discount,
        decimal taxRate,
        Product product
    ) => Create(parentId, lineNumber, quantity, product.SellPrice, discount, taxRate, product);

    // A purchase line buys at the price on the supplier's invoice.
    public static Result<InvoiceLine> CreatePurchase(
        InvoiceId parentId,
        int lineNumber,
        int quantity,
        Money unitPrice,
        Money discount,
        decimal taxRate,
        Product product
    ) => Create(parentId, lineNumber, quantity, unitPrice, discount, taxRate, product);

    private static Result<InvoiceLine> Create(
        InvoiceId parentId,
        int lineNumber,
        int quantity,
        Money unitPrice,
        Money discount,
        decimal taxRate,
        Product product
    )
    {
        GuardLineNumber(lineNumber);

        // Checks before the arithmetic: Money's operators throw on misuse, so bad input must never reach them.
        var checks = Result.Collect(
            ValidQuantity(quantity).Under(nameof(quantity)),
            ValidTaxRate(taxRate).Under(nameof(taxRate)),
            NotArchived(product).Under(nameof(product))
        );
        if (checks is Failure failure)
        {
            return failure;
        }

        /*
         Net: max(0, Gross − Discount)
        Tax: Net × TaxRate, rounded to 2 places, MidpointRounding.AwayFromZero
        Total: Net + Tax
        */
        var gross = unitPrice * quantity;
        Money net;
        if (gross.Amount <= discount.Amount)
        {
            net = Money.Zero;
        }
        else
        {
            net = gross - discount;
        }
        var tax = net * taxRate;
        var total = net + tax;
        var snapshot = new InvoiceLineSnapshot { ProductName = product.Name.Name };

        return new Success<InvoiceLine>(
            new InvoiceLine(
                InvoiceLineId.New(),
                parentId,
                lineNumber,
                product.Id,
                quantity,
                unitPrice,
                discount,
                taxRate,
                gross,
                net,
                tax,
                total,
                snapshot
            )
        );
    }
}
