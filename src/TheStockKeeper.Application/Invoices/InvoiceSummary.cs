using System.Linq.Expressions;
using TheStockKeeper.Application.Common;
using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Invoices;

namespace TheStockKeeper.Application.Invoices;

// One row of the invoices table. The counterparty's name comes from the invoice's snapshot (what was printed), never
// from the person's current row.
public sealed class InvoiceSummary : IProjectable<Invoice, InvoiceSummary>
{
    public required InvoiceId Id { get; init; }
    public int? SellNumber { get; init; }
    public SupplierBuyNumber? BuyNumber { get; init; }
    public required DateTime IssueDate { get; init; }
    public required string CounterpartyName { get; init; }
    public required Money Net { get; init; }
    public required Money Tax { get; init; }
    public required Money Total { get; init; }

    public static Expression<Func<Invoice, InvoiceSummary>> Projection =>
        i => new InvoiceSummary
        {
            Id = i.Id,
            SellNumber = i.SellNumber,
            BuyNumber = i.BuyNumber,
            IssueDate = i.IssueDate,
            CounterpartyName = i.Snapshot.CounterpartyName,
            Net = i.Net,
            Tax = i.Tax,
            Total = i.Total,
        };

    public static InvoiceSummary From(Invoice invoice) =>
        Projections<Invoice, InvoiceSummary>.Map(invoice);
}
