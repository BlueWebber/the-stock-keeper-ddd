using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Application.Invoices;

public interface IInvoiceQueries
{
    // Newest first (issue date, then ID as the tie-breaker).
    Task<IReadOnlyCollection<InvoiceSummary>> List(int skip, int take, CancellationToken ct);
}

public sealed record GetInvoicesQuery
{
    public required int Page { get; init; }
}

public sealed class GetInvoicesHandler(IInvoiceQueries invoiceQueries)
{
    public const int EntriesPerPage = 20;

    public async Task<Result<IReadOnlyCollection<InvoiceSummary>>> HandleAsync(
        GetInvoicesQuery query,
        CancellationToken ct
    )
    {
        if (query.Page < 1)
        {
            return new Rejected(InvoiceApplicationErrors.PageLessThanOne).Under(
                nameof(GetInvoicesQuery.Page)
            );
        }

        return new Success<IReadOnlyCollection<InvoiceSummary>>(
            // Pages are one-based: page 1 skips nothing.
            await invoiceQueries.List((query.Page - 1) * EntriesPerPage, EntriesPerPage, ct)
        );
    }
}
