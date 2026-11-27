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

    public static Result<InvoiceLine> Create(
        InvoiceId parentId,
        int lineNumber,
        ProductId productId,
        int quantity,
        Money unitPrice,
        Money discount,
        decimal taxRate,
        string productName
    )
    {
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
        var snapshot = new InvoiceLineSnapshot { ProductName = productName };

        return new Success<InvoiceLine>(
            new InvoiceLine(
                InvoiceLineId.New(),
                parentId,
                lineNumber,
                productId,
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
