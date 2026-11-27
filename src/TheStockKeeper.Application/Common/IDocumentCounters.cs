namespace TheStockKeeper.Application.Common;

public enum DocumentCounter
{
    // Every invoice, sale or purchase: the value an invoice draft sends back (catches double submits).
    Invoice,

    // Sales only: the printed, gap-free SellNumber.
    Sale,

    // Amendments: the printed AmendmentNumber.
    Amendment,
}

public interface IDocumentCounters
{
    // The last value handed out, without locking (for a draft to send back later).
    Task<int> LastAsync(DocumentCounter counter, CancellationToken ct);

    // Increments and returns the new value. Must run inside a transaction: the row stays locked until it commits or
    // rolls back, so a second issue waits its turn, and a rollback gives the number back (no gaps). Lock order
    // everywhere: Invoice before Sale, counters before products.
    Task<int> NextAsync(DocumentCounter counter, CancellationToken ct);
}
