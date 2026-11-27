namespace TheStockKeeper.Infrastructure.Persistence.Counters;

// One row per numbered sequence: 'invoice' (sales + purchases: the value a draft sends back), 'sale' (the printed
// SellNumber), 'amendment' (AmendmentNumber). Not a domain type: only the counters adapter touches it.
internal sealed class DocumentCounterRow
{
    public string Kind { get; set; } = "";
    public int Last { get; set; }
}
