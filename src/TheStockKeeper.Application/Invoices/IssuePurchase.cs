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
    Issuing a purchase: the rules the handler follows.

    Parsing (untrusted in, trusted out)
    P1  The header (counterparty, issueDate, buyNumber) is parsed first, its failures together; a header failure
        returns alone, before any line is looked at.
    P2  Places on the wire: counterparty, issueDate, buyNumber, lines.{n}.{field}, where n is the LINE NUMBER (the
        first line is lines.1), never the index.
    P3  The issue date arrives as Cairo wall-clock time and is stored as UTC (ILocalTimeProvider.ToUtc). A time that
        never happened (skipped when the clocks go forward) is refused at issueDate: issueDate.skippedByClockChange.
    P4  The buy number is the supplier's, parsed by SupplierBuyNumber.Create at buyNumber.
    P5  Each line's unit price is the supplier's, parsed by Money.Of at lines.{n}.unitPrice.

    Loading
    P6  The counterparty must exist, else NotFound at counterparty.
    P7  Lines are parsed, loaded (one lookup per line) and built in one pass. Failures are kept by kind (R10):
        rejections (parsing, the line's domain rules) come back before unknown products (NotFound at
        lines.{n}.product); every failing line is reported, not just the first.

    Concurrency
    P8  The draft's product versions must still hold at save: hand each product the draft's version
        (IProductRepository.ExpectVersion) so the UPDATE checks it atomically; no check-then-save window.
        A save Conflict becomes ONE general 409, invoice.staleProducts (the frontend refreshes every line anyway).
    P9  The 'invoice' counter is taken inside one transaction, under its lock (held until commit). A purchase takes
        no 'sale' number.
    P10 The 'invoice' counter's previous value must equal the draft's lastIssued, else a general 409
        invoice.staleDraft(current value) (a double submit or a second tab).
    P11 Any failure after the transaction began returns without committing: disposing the transaction rolls back
        the counter and any stock moves.

    Building (the domain's rules; the handler places what the domain doesn't name)
    P12 Lines (InvoiceLine.CreatePurchase) are numbered 1, 2, 3, ... in the order sent, all belonging to the new
        invoice's ID; a line failure lands under lines.{n}.
    P13 The invoice (Invoice.CreatePurchase): its failures keep the domain's names (counterparty, issueDate,
        lines.{n}.product), and unnamed ones become general (AsGeneralUnlessNamed).
    P14 The domain receives "now" from the provider (UtcNow), never reads a clock itself.

    Effects
    P15 Stock moves with the invoice, in the same transaction: Product.RecordPurchase per line, with today (Cairo,
        the entry day) as the restock day. A refused move lands at lines.{n}.
    P16 Only after every check: add the invoice, save, then commit.
    P17 Success returns the invoice's summary row (InvoiceSummary.From).
*/

public sealed record IssuePurchaseLine
{
    public required Guid Product { get; init; }

    // The product's version as the draft saw it (from the product list).
    public required uint Version { get; init; }
    public required int Quantity { get; init; }

    // The supplier's price, as printed on their invoice.
    public required decimal UnitPrice { get; init; }
    public required decimal Discount { get; init; }

    // A fraction: 0.14 is 14%.
    public required decimal TaxRate { get; init; }
}

public sealed record IssuePurchaseCommand
{
    // A supplier.
    public required Guid Counterparty { get; init; }

    // Cairo wall-clock time, as the clerk sees it; the handler converts it to UTC.
    public required DateTime IssueDate { get; init; }

    // The supplier's invoice number.
    public required string BuyNumber { get; init; }

    // The 'invoice' counter's value when the draft opened (GET invoices/last-issued).
    public required int LastIssued { get; init; }
    public required IReadOnlyList<IssuePurchaseLine> Lines { get; init; }
}

public sealed class IssuePurchaseHandler(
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
        IssuePurchaseCommand command,
        CancellationToken ct
    )
    {
        var invoiceId = InvoiceId.New();

        // P1, P3, P4
        var header = Result.Collect(
            PersonId.From(command.Counterparty).Under(nameof(command.Counterparty)),
            IssueDateUtc(command.IssueDate).Under(nameof(command.IssueDate)),
            SupplierBuyNumber.Create(command.BuyNumber).Under(nameof(command.BuyNumber))
        );

        if (header is not Success parsed)
        {
            return header.GetFailure();
        }

        // P6
        var personFound = await personRepository.FindByIdAsync(
            parsed.GetResult<PersonId>(nameof(command.Counterparty)),
            ct
        );

        if (personFound is not Success<Person> { Content: var person })
        {
            return personFound.Under(nameof(command.Counterparty)).GetFailure();
        }

        // P5, P7, P8, P12
        var loadLines = await BuildLinesAsync(command.Lines, invoiceId, ct);

        if (loadLines is not Success<IReadOnlyList<BuiltLine>> { Content: var built })
        {
            return loadLines.Under(nameof(command.Lines)).GetFailure();
        }

        // P9, P11: from here on, returning without a commit rolls everything back.
        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);

        // P10
        var issued = await counters.NextAsync(DocumentCounter.Invoice, ct);

        if (issued - 1 != command.LastIssued)
        {
            Result stale = new Conflict(InvoiceApplicationErrors.StaleDraft(issued - 1));
            return stale.AsGeneral().GetFailure();
        }

        // P13, P14
        var invoiceCreation = Invoice.CreatePurchase(
            invoiceId,
            parsed.GetResult<SupplierBuyNumber>(nameof(command.BuyNumber)),
            parsed.GetResult<DateTime>(nameof(command.IssueDate)),
            time.UtcNow(),
            [.. built.Select(b => b.Line)],
            person
        );

        if (invoiceCreation is not Success<Invoice> { Content: var invoice })
        {
            return invoiceCreation.AsGeneralUnlessNamed().GetFailure();
        }

        // P15
        var today = time.Today();
        List<Result> moves = [];

        foreach (var (line, product) in built)
        {
            moves.Add(product.RecordPurchase(line.Quantity, today).Under(LineKey(line.LineNumber)));
        }

        if (Result.Collect([.. moves]) is Failure moveFailure)
        {
            return moveFailure.Under(nameof(command.Lines));
        }

        // P16, P8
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

        // P17
        return new Success<InvoiceSummary>(InvoiceSummary.From(invoice));
    }

    // P3: a Cairo wall-clock time as UTC, refused when the clocks skipped it.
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
        IReadOnlyCollection<IssuePurchaseLine> sent,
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
                Money.Of(line.UnitPrice).Under(nameof(line.UnitPrice)),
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

            // P8: the save's UPDATE checks the draft's version, atomically; a stale draft surfaces there as a Conflict.
            productRepository.ExpectVersion(product, line.Version);

            var built = InvoiceLine.CreatePurchase(
                invoiceId,
                index + 1,
                line.Quantity,
                parsed.GetResult<Money>(nameof(line.UnitPrice)),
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
