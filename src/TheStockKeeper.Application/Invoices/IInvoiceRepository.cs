using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.Invoices;

namespace TheStockKeeper.Application.Invoices;

public interface IInvoiceRepository
{
    // Loads the invoice with its lines, in line-number order.
    Task<Result<Invoice>> FindByIdAsync(InvoiceId id, CancellationToken ct);
    void Add(Invoice invoice);
}
