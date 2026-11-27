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

public sealed record IssueInvoiceLine
{
    public required Guid ProductId { get; init; }

    // The product's version as the draft saw it (from the product list).
    public required uint Version { get; init; }
    public required int Quantity { get; init; }

    // Purchases only: the supplier's price. A sale line takes the product's sell price, so a sent one is ignored.
    public decimal? UnitPrice { get; init; }
    public required decimal Discount { get; init; }

    // A fraction: 0.14 is 14%.
    public required decimal TaxRate { get; init; }
}

public sealed record IssueInvoiceCommand
{
    public required Guid CounterpartyId { get; init; }

    // UTC.
    public required DateTime IssueDate { get; init; }

    // The supplier's invoice number: present for a purchase, absent for a sale (the kind follows from it).
    public string? BuyNumber { get; init; }

    // The 'invoice' counter's value when the draft opened (GET invoices/last-issued).
    public required int LastIssued { get; init; }
    public required IReadOnlyList<IssueInvoiceLine> Lines { get; init; }
}

public sealed class IssueInvoiceHandler(
    IPersonRepository personRepository,
    IProductRepository productRepository,
    IInvoiceRepository invoiceRepository,
    IDocumentCounters counters,
    ILocalTimeProvider time,
    IUnitOfWork unitOfWork
)
{
    public async Task<Result<InvoiceSummary>> HandleAsync(
        IssueInvoiceCommand command,
        CancellationToken ct
    )
    {
        var isSale = command.BuyNumber is null;

        // 1. Parse the input: every field, every line, all failures together.
        var parsed = Result.Collect(
            PersonId.From(command.CounterpartyId).Under(nameof(command.CounterpartyId)),
            Result
                .Optional(command.BuyNumber, SupplierBuyNumber.Create)
                .Under(nameof(command.BuyNumber)),
            Result
                .Collect([
                    .. command.Lines.Select((line, i) => ParseLine(line, isSale).Under(Index(i))),
                ])
                .Under(nameof(command.Lines))
        );
        if (parsed is not Success values)
        {
            return parsed.GetFailure();
        }

        // 2. Load what the invoice is built from.
        var counterpartyFound = await personRepository.FindByIdAsync(
            values.GetResult<PersonId>(nameof(command.CounterpartyId)),
            ct
        );
        if (counterpartyFound is not Success<Person> { Content: var counterparty })
        {
            return counterpartyFound.Under(nameof(command.CounterpartyId)).GetFailure();
        }

        var productIds = command
            .Lines.Select(
                (_, i) => LineValue<ProductId>(values, i, nameof(IssueInvoiceLine.ProductId))
            )
            .ToList();
        var products = await productRepository.FindByIdsAsync(productIds, ct);

        var found = Result.Collect([
            .. productIds.Select(
                (id, i) =>
                    (
                        products.ContainsKey(id)
                            ? new Success()
                            : (Result)new NotFound(PersistenceErrors.ProductNotFound)
                    )
                        .Under(nameof(IssueInvoiceLine.ProductId))
                        .Under(Index(i))
            ),
        ]);
        if (found is Failure)
        {
            return found.Under(nameof(command.Lines)).GetFailure();
        }

        // 3. Refuse a draft built on products that changed since it loaded them.
        var current = Result.Collect([
            .. command.Lines.Select(
                (line, i) =>
                    (
                        products[productIds[i]].Version == line.Version
                            ? new Success()
                            : (Result)new Conflict(InvoiceApplicationErrors.StaleProduct)
                    )
                        .Under(nameof(IssueInvoiceLine.Version))
                        .Under(Index(i))
            ),
        ]);
        if (current is Failure)
        {
            return current.Under(nameof(command.Lines)).GetFailure();
        }

        // 4. Numbers, under the counter locks (held until commit): 'invoice' first, then 'sale'.
        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);

        var issued = await counters.NextAsync(DocumentCounter.Invoice, ct);
        if (issued - 1 != command.LastIssued)
        {
            // Disposing the transaction rolls the increment back.
            Result stale = new Conflict(InvoiceApplicationErrors.StaleDraft(issued - 1));
            return stale.AsGeneral().GetFailure();
        }
        int? sellNumber = isSale ? await counters.NextAsync(DocumentCounter.Sale, ct) : null;

        // 5. Build the lines, then the invoice (the domain's rules).
        var id = InvoiceId.New();
        var built = Result.Collect([
            .. command.Lines.Select(
                (line, i) =>
                {
                    var product = products[productIds[i]];
                    var unitPrice = isSale
                        ? product.SellPrice
                        : LineValue<Optional<Money>>(
                            values,
                            i,
                            nameof(IssueInvoiceLine.UnitPrice)
                        ).Value!;
                    return InvoiceLine
                        .Create(
                            id,
                            i + 1,
                            line.Quantity,
                            unitPrice,
                            LineValue<Money>(values, i, nameof(IssueInvoiceLine.Discount)),
                            line.TaxRate,
                            product
                        )
                        .Under(Index(i));
                }
            ),
        ]);
        if (built is not Success builtLines)
        {
            return built.Under(nameof(command.Lines)).GetFailure();
        }

        var lines = command
            .Lines.Select((_, i) => builtLines.GetResult<InvoiceLine>(Index(i)))
            .ToList();
        var buyNumber = values.GetResult<Optional<SupplierBuyNumber>>(nameof(command.BuyNumber));

        var create = Invoice.Create(
            id,
            sellNumber,
            buyNumber,
            command.IssueDate,
            time.UtcNow(),
            lines,
            counterparty
        );
        if (create is not Success<Invoice> { Content: var invoice })
        {
            return create.AsGeneralUnlessNamed().GetFailure();
        }

        // 6. Stock moves with the invoice, in the same transaction.
        var today = time.Today();
        foreach (var line in invoice.Lines)
        {
            var product = products[line.ProductId];
            if (isSale)
            {
                product.RecordSale(line.Quantity);
            }
            else
            {
                product.RecordPurchase(line.Quantity, today);
            }
        }

        invoiceRepository.Add(invoice);
        if (await unitOfWork.SaveChangesAsync(ct) is Failure failure)
        {
            return failure.AsGeneral();
        }
        await transaction.CommitAsync(ct);

        return new Success<InvoiceSummary>(InvoiceSummary.From(invoice));
    }

    private static Result ParseLine(IssueInvoiceLine line, bool isSale) =>
        Result.Collect(
            ProductId.From(line.ProductId).Under(nameof(line.ProductId)),
            Money.Of(line.Discount).Under(nameof(line.Discount)),
            // The slot exists on every run (R1); only purchases parse it.
            Result
                .Optional(sent: !isSale, () =>
                    line.UnitPrice is { } price
                        ? Money.Of(price)
                        : new Rejected(InvoiceApplicationErrors.UnitPriceRequired)
                )
                .Under(nameof(line.UnitPrice))
        );

    private static T LineValue<T>(Success values, int index, string field)
        where T : notnull =>
        values.GetResult<T>(nameof(IssueInvoiceCommand.Lines), Index(index), field);

    // A line's place on the wire: lines.0.quantity, lines.1.discount, ...
    private static string Index(int i) =>
        i.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
