using Microsoft.EntityFrameworkCore;
using TheStockKeeper.Application.Common;
using TheStockKeeper.Application.Invoices;
using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.Invoices;

namespace TheStockKeeper.Infrastructure.Persistence.Repositories;

internal sealed class InvoiceRepository(StockKeeperContext db) : IInvoiceRepository
{
    public async Task<Result<Invoice>> FindByIdAsync(InvoiceId id, CancellationToken ct)
    {
        // The only place invoices are loaded: the Include orders the lines, so Invoice.Lines is always in Sno order.
        var invoice = await db.Set<Invoice>()
            .Include(i => i.Lines.OrderBy(l => l.LineNumber))
            .FirstOrDefaultAsync(i => i.Id == id, ct);
        return invoice is null
            ? new NotFound(PersistenceErrors.InvoiceNotFound)
            : new Success<Invoice>(invoice);
    }

    // No I/O: stages the insert (the invoice and its lines); the unit of work's SaveChangesAsync writes it.
    public void Add(Invoice invoice)
    {
        db.Set<Invoice>().Add(invoice);
    }
}
