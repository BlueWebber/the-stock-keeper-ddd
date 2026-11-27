namespace TheStockKeeper.Domain.Invoices;

/*
Snapshot: JSONB {CounterpartyName, CounterpartyPhone, CounterpartyEmail}, kept after the person is deleted (tax retention)
*/
public sealed record InvoiceSnapshot
{
    public required string CounterpartyName { get; init; }
    public string? CounterpartyPhone { get; init; }
    public string? CounterpartyEmail { get; init; }
}
