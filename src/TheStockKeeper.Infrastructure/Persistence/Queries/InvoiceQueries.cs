using Microsoft.EntityFrameworkCore;
using TheStockKeeper.Application.Invoices;
using TheStockKeeper.Domain.Invoices;

namespace TheStockKeeper.Infrastructure.Persistence.Queries;

internal sealed class InvoiceQueries(StockKeeperContext db) : IInvoiceQueries
{
    public async Task<IReadOnlyCollection<InvoiceSummary>> List(
        int skip,
        int take,
        CancellationToken ct
    )
    {
        return (
            await db.Set<Invoice>()
                // Newest first; the ID breaks ties between equal dates, so paging never repeats or skips a row.
                .OrderByDescending(i => i.IssueDate)
                .ThenBy(i => i.Id)
                .Skip(skip)
                .Take(take)
                .ProjectTo<Invoice, InvoiceSummary>()
                .ToListAsync(ct)
        ).AsReadOnly();
    }
}
