namespace TheStockKeeper.Domain.Invoices;

/*
Snapshot: JSONB {ItemName}
*/

public sealed record InvoiceLineSnapshot
{
    public required string ProductName { get; init; }
}
