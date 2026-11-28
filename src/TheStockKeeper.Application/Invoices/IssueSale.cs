using TheStockKeeper.Application.Common;
using TheStockKeeper.Application.People;
using TheStockKeeper.Application.Products;
using TheStockKeeper.Application.Time;
using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.Invoices;
using TheStockKeeper.Domain.People;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Application.Invoices;

/*
    Issuing a sale: the rules the handler follows.

    Parsing (untrusted in, trusted out)
    S1  The header (counterparty, issueDate) is parsed first, its failures together; a header failure returns alone,
        before any line is looked at.
    S2  Places on the wire: counterparty, issueDate, lines.{n}.{field}, where n is the LINE NUMBER (the first line is
        lines.1), never the index.
    S3  The issue date arrives as Cairo wall-clock time and is stored as UTC (ILocalTimeProvider.ToUtc). A time that
        never happened (skipped when the clocks go forward) is refused at issueDate: issueDate.skippedByClockChange.
    S4  A sale line has no unit price: InvoiceLine.CreateSale takes the product's sell price.

    Loading
    S5  The counterparty must exist, else NotFound at counterparty.
    S6  Lines are parsed, loaded (one lookup per line) and built in one pass. Failures are kept by kind (R10):
        rejections (parsing, the line's domain rules) come back before unknown products (NotFound at
        lines.{n}.product); every failing line is reported, not just the first.

    Concurrency
    S7  The draft's product versions must still hold at save: hand each product the draft's version
        (IProductRepository.ExpectVersion) so the UPDATE checks it atomically; no check-then-save window.
        A save Conflict becomes ONE general 409, invoice.staleProducts (the frontend refreshes every line anyway).
    S8  Numbers are taken inside one transaction, under the counter locks, always in the same order:
        'invoice' first, then 'sale' (the printed SellNumber). Locks are held until commit.
    S9  The 'invoice' counter's previous value must equal the draft's lastIssued, else a general 409
        invoice.staleDraft(current value) (a double submit or a second tab).
    S10 Any failure after the transaction began returns without committing: disposing the transaction rolls back
        the counters and any stock moves.

    Building (the domain's rules; the handler places what the domain doesn't name)
    S11 Lines (InvoiceLine.CreateSale) are numbered 1, 2, 3, ... in the order sent, all belonging to the new invoice's
        ID; a line failure lands under lines.{n}.
    S12 The invoice (Invoice.CreateSale): its failures keep the domain's names (counterparty, issueDate,
        lines.{n}.product), and unnamed ones become general (AsGeneralUnlessNamed).
    S13 The domain receives "now" from the provider (UtcNow), never reads a clock itself.

    Effects
    S14 Stock moves with the invoice, in the same transaction: Product.RecordSale per line (stock may go negative).
        A refused move lands at lines.{n}.
    S15 Only after every check: add the invoice, save, then commit.
    S16 Success returns the invoice's summary row (InvoiceSummary.From).
*/

public sealed record IssueSaleLine
{
    public required Guid Product { get; init; }

    // The product's version as the draft saw it (from the product list).
    public required uint Version { get; init; }
    public required int Quantity { get; init; }
    public required decimal Discount { get; init; }

    // A fraction: 0.14 is 14%.
    public required decimal TaxRate { get; init; }
}

public sealed record IssueSaleCommand
{
    // A customer.
    public required Guid Counterparty { get; init; }

    // Cairo wall-clock time, as the clerk sees it; the handler converts it to UTC.
    public required DateTime IssueDate { get; init; }

    // The 'invoice' counter's value when the draft opened (GET invoices/last-issued).
    public required int LastIssued { get; init; }
    public required IReadOnlyList<IssueSaleLine> Lines { get; init; }
}

public sealed class IssueSaleHandler(
    IPersonRepository personRepository,
    IProductRepository productRepository,
    IInvoiceRepository invoiceRepository,
    IDocumentCounters counters,
    ILocalTimeProvider time,
    IUnitOfWork unitOfWork
)
{
    // A built line with the product it moves (the stock move needs it after the invoice is built).
    private sealed record BuiltLine(InvoiceLine Line, Product Product);

    public async Task<Result<InvoiceSummary>> HandleAsync(
        IssueSaleCommand command,
        CancellationToken ct
    )
    {
        var invoiceId = InvoiceId.New();

        // S1, S3
        var header = Result.Collect(
            PersonId.From(command.Counterparty).Under(nameof(command.Counterparty)),
            IssueDateUtc(command.IssueDate).Under(nameof(command.IssueDate))
        );

        if (header is not Success parsed)
        {
            return header.GetFailure();
        }

        // S5
        var personFound = await personRepository.FindByIdAsync(
            parsed.GetResult<PersonId>(nameof(command.Counterparty)),
            ct
        );

        if (personFound is not Success<Person> { Content: var person })
        {
            return personFound.Under(nameof(command.Counterparty)).GetFailure();
        }

        // S6, S7, S11
        var loadLines = await BuildLinesAsync(command.Lines, invoiceId, ct);

        if (loadLines is not Success<IReadOnlyList<BuiltLine>> { Content: var built })
        {
            return loadLines.Under(nameof(command.Lines)).GetFailure();
        }

        // S8, S10: from here on, returning without a commit rolls everything back.
        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);

        // S9
        var issued = await counters.NextAsync(DocumentCounter.Invoice, ct);

        if (issued - 1 != command.LastIssued)
        {
            Result stale = new Conflict(InvoiceApplicationErrors.StaleDraft(issued - 1));
            return stale.AsGeneral().GetFailure();
        }

        var sellNumber = await counters.NextAsync(DocumentCounter.Sale, ct);

        // S12, S13
        var invoiceCreation = Invoice.CreateSale(
            invoiceId,
            sellNumber,
            parsed.GetResult<DateTime>(nameof(command.IssueDate)),
            time.UtcNow(),
            [.. built.Select(b => b.Line)],
            person
        );

        if (invoiceCreation is not Success<Invoice> { Content: var invoice })
        {
            return invoiceCreation.AsGeneralUnlessNamed().GetFailure();
        }

        // S14
        List<Result> moves = [];

        foreach (var (line, product) in built)
        {
            moves.Add(product.RecordSale(line.Quantity).Under(LineKey(line.LineNumber)));
        }

        if (Result.Collect([.. moves]) is Failure moveFailure)
        {
            return moveFailure.Under(nameof(command.Lines));
        }

        // S15, S7
        invoiceRepository.Add(invoice);

        var invoiceSave = await unitOfWork.SaveChangesAsync(ct);

        if (invoiceSave is Failure saveFailure)
        {
            Result staleProducts = new Conflict(InvoiceApplicationErrors.StaleProducts);
            return saveFailure is Conflict
                ? staleProducts.AsGeneral().GetFailure()
                : saveFailure.AsGeneral();
        }

        await transaction.CommitAsync(ct);

        // S16
        return new Success<InvoiceSummary>(InvoiceSummary.From(invoice));
    }

    // S3: a Cairo wall-clock time as UTC, refused when the clocks skipped it.
    private Result<DateTime> IssueDateUtc(DateTime local)
    {
        if (time.ToUtc(local) is not { } utc)
        {
            return new Rejected(InvoiceApplicationErrors.IssueDateSkipped);
        }

        return new Success<DateTime>(utc);
    }

    // Parses, loads and builds every line in one pass. Failures are kept by kind, because Collect refuses mixed kinds
    // (R10): rejections (bad input, the domain's rules) win over unknown products. Each failure is placed under its
    // line number as it happens; the caller places the whole under lines.
    private async Task<Result<IReadOnlyList<BuiltLine>>> BuildLinesAsync(
        IReadOnlyCollection<IssueSaleLine> sent,
        InvoiceId invoiceId,
        CancellationToken ct
    )
    {
        var rejecteds = Result.Collect();
        var notFounds = Result.Collect();
        List<BuiltLine> lines = [];
        foreach (var (index, line) in sent.Index())
        {
            var parse = Result.Collect(
                Money.Of(line.Discount).Under(nameof(line.Discount)),
                ProductId.From(line.Product).Under(nameof(line.Product))
            );
            if (parse is not Success parsed)
            {
                rejecteds = Result.Collect(rejecteds, OnLine(parse.GetFailure(), index));
                continue;
            }

            var found = await productRepository.FindByIdAsync(
                parsed.GetResult<ProductId>(nameof(line.Product)),
                ct
            );
            if (found is not Success<Product> { Content: var product })
            {
                notFounds = Result.Collect(
                    notFounds,
                    OnLine(found.Under(nameof(line.Product)).GetFailure(), index)
                );
                continue;
            }

            // S7: the save's UPDATE checks the draft's version, atomically; a stale draft surfaces there as a Conflict.
            productRepository.ExpectVersion(product, line.Version);

            var built = InvoiceLine.CreateSale(
                invoiceId,
                index + 1,
                line.Quantity,
                parsed.GetResult<Money>(nameof(line.Discount)),
                line.TaxRate,
                product
            );
            if (built is not Success<InvoiceLine> { Content: var created })
            {
                rejecteds = Result.Collect(rejecteds, OnLine(built.GetFailure(), index));
                continue;
            }

            lines.Add(new BuiltLine(created, product));
        }

        if (rejecteds is Failure rejected)
        {
            return rejected;
        }
        if (notFounds is Failure notFound)
        {
            return notFound;
        }
        return new Success<IReadOnlyList<BuiltLine>>(lines);
    }

    // Returns a Result, not a Failure: Collect takes IUnion, so a bare Failure would reach it unconverted and throw.
    private static Result OnLine(Failure failure, int index)
    {
        Result result = failure;
        return result.Under(LineKey(index + 1));
    }

    // A line's place on the wire is its line number, what the frontend speaks: the first line is lines.1.
    private static string LineKey(int lineNumber) =>
        lineNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
