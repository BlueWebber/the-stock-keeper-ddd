using Microsoft.EntityFrameworkCore;
using TheStockKeeper.Application.Common;

namespace TheStockKeeper.Infrastructure.Persistence.Counters;

internal sealed class DocumentCounters(StockKeeperContext db) : IDocumentCounters
{
    public const string InvoiceKind = "invoice";
    public const string SaleKind = "sale";
    public const string AmendmentKind = "amendment";

    public async Task<int> LastAsync(DocumentCounter counter, CancellationToken ct)
    {
        var kind = KindOf(counter);
        var row = await db.Set<DocumentCounterRow>()
            .AsNoTracking()
            .SingleAsync(c => c.Kind == kind, ct);
        return row.Last;
    }

    public async Task<int> NextAsync(DocumentCounter counter, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "a counter must be incremented inside a transaction, or its lock is released at once"
            );
        }

        var kind = KindOf(counter);
        // UPDATE locks the row until the transaction ends; RETURNING hands back the new value in the same statement.
        // Not composed (no FirstAsync over it), so EF runs the SQL as written.
        var values = await db
            .Database.SqlQuery<int>(
                $"""UPDATE "DocumentCounters" SET "Last" = "Last" + 1 WHERE "Kind" = {kind} RETURNING "Last" AS "Value" """
            )
            .ToListAsync(ct);
        return values.Single();
    }

    private static string KindOf(DocumentCounter counter) =>
        counter switch
        {
            DocumentCounter.Invoice => InvoiceKind,
            DocumentCounter.Sale => SaleKind,
            DocumentCounter.Amendment => AmendmentKind,
            _ => throw new ArgumentOutOfRangeException(nameof(counter), counter, null),
        };
}
