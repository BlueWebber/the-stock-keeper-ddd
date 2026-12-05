using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.People;

namespace TheStockKeeper.Domain.Invoices;

/*
    InvoiceId: generated Guid, the identity (used in URLs and the API, hidden on screen)
    SellNumber: from document_counters 'sale' under a lock, gap-free, unique index (where not null)
    BuyNumber: the supplier's number as written on their invoice, not unique (suppliers may wrap)
    SellNumber XOR BuyNumber: exactly one is present, which one decides the kind (sale or purchase); guaranteed by
                              the two factories, CreateSale and CreatePurchase
    IssueDate: DateTime, entered (frontend defaults to now), stored in UTC; must be ≤ server now + 5 minutes,
               otherwise refused (the frontend compares its clock with the response's Date header)
    CounterpartyId: person ID, not a foreign key (people are hard-deleted); role must match the kind
                    (customer for a sale, supplier for a purchase), checked by the backend
    Net, Tax, Total: stored, sums of the original lines, frozen at issue
    Snapshot: JSONB {CounterpartyName, CounterpartyPhone, CounterpartyEmail}, kept after the person is deleted
               (tax retention)
    Immutable once issued, never deleted
    Stock effect on issue: sale subtracts, purchase adds (overselling allowed); purchase sets LastRestock
*/
public sealed class Invoice : AggregateRoot<InvoiceId>
{
    public const int AllowedClockSkewMinutes = 5;
    public int? SellNumber { get; }
    public SupplierBuyNumber? BuyNumber { get; }
    public DateTime IssueDate { get; }
    public PersonId CounterpartyId { get; }
    public Money Net { get; }
    public Money Tax { get; }
    public Money Total { get; }

    // EF fills the field (found by name) when loading; the repository's Include orders it by LineNumber.
    private readonly List<InvoiceLine> _lines = [];
    public IReadOnlyCollection<InvoiceLine> Lines => _lines;
    public InvoiceSnapshot Snapshot { get; }

    // For EF only: navigations (the lines) and JSON complex types (the snapshot) can't be bound through a constructor,
    // so EF calls this one and sets those two afterwards.
    private Invoice(
        InvoiceId id,
        int? sellNumber,
        SupplierBuyNumber? buyNumber,
        DateTime issueDate,
        PersonId counterpartyId,
        Money net,
        Money tax,
        Money total
    )
        : base(id)
    {
        SellNumber = sellNumber;
        BuyNumber = buyNumber;
        IssueDate = issueDate;
        CounterpartyId = counterpartyId;
        Net = net;
        Tax = tax;
        Total = total;
        Snapshot = null!;
    }

    private Invoice(
        InvoiceId id,
        int? sellNumber,
        SupplierBuyNumber? buyNumber,
        DateTime issueDate,
        PersonId counterpartyId,
        Money net,
        Money tax,
        Money total,
        IReadOnlyCollection<InvoiceLine> invoiceLines,
        InvoiceSnapshot snapshot
    )
        : base(id)
    {
        SellNumber = sellNumber;
        BuyNumber = buyNumber;
        IssueDate = issueDate;
        CounterpartyId = counterpartyId;
        Net = net;
        Tax = tax;
        Total = total;
        _lines = [.. invoiceLines];
        Snapshot = snapshot;
    }

    // An invoice records something sold or bought: at least one line. General: it's about the invoice as a whole,
    // not a field.
    private static Result HasLines(IReadOnlyCollection<InvoiceLine> lines)
    {
        if (lines.Count is 0)
        {
            return new Rejected(InvoiceErrors.General.NoLines);
        }
        return new Success();
    }

    // A sale goes to a customer, a purchase comes from a supplier.
    private static Result ValidCounterparty(Person counterparty, bool isSale)
    {
        if (isSale && counterparty.Role != PersonRole.Customer)
        {
            return new Rejected(InvoiceErrors.Counterparty.SellingToSupplier);
        }
        if (!isSale && counterparty.Role != PersonRole.Supplier)
        {
            return new Rejected(InvoiceErrors.Counterparty.BuyingFromCustomer);
        }
        return new Success();
    }

    private static Result ValidIssueDate(DateTime issueDate, DateTime now)
    {
        if (issueDate > now.AddMinutes(AllowedClockSkewMinutes))
        {
            return new Rejected(InvoiceErrors.IssueDate.InTheFuture);
        }
        return new Success();
    }

    // The caller numbers the lines and gives them their parent, so a break in either is the caller's bug, not
    // something a user typed: thrown, not returned.
    private static void GuardSequence(IReadOnlyCollection<InvoiceLine> lines)
    {
        var expected = 1;
        foreach (var line in lines)
        {
            if (line.LineNumber != expected)
            {
                throw new ArgumentException(
                    $"Line numbers must run 1, 2, 3, ... with no gaps; found {line.LineNumber} where {expected} was expected.",
                    nameof(lines)
                );
            }
            expected++;
        }
    }

    private static void GuardParent(IReadOnlyCollection<InvoiceLine> lines, InvoiceId parentId)
    {
        foreach (var line in lines)
        {
            if (line.ParentId != parentId)
            {
                throw new ArgumentException(
                    $"Line {line.LineNumber} belongs to invoice {line.ParentId}, not {parentId}.",
                    nameof(lines)
                );
            }
        }
    }

    // One item = one line. Every repeat is reported on its own line (by line number, what the frontend speaks), with
    // the line that has the product first; under the caller's Under(nameof(lines)) it lands at lines.{n}.product.
    private static Result NoDuplicates(IReadOnlyCollection<InvoiceLine> lines)
    {
        var firstLineOf = new Dictionary<Products.ProductId, int>();
        var repeats = new List<Result>();
        foreach (var line in lines)
        {
            if (firstLineOf.TryGetValue(line.ProductId, out var firstLine))
            {
                repeats.Add(
                    new Rejected(InvoiceErrors.Product.Duplicate(firstLine))
                        .Under(nameof(Products.Product))
                        .Under(
                            line.LineNumber.ToString(
                                System.Globalization.CultureInfo.InvariantCulture
                            )
                        )
                );
            }
            else
            {
                firstLineOf[line.ProductId] = line.LineNumber;
            }
        }
        return repeats.Count is 0 ? new Success() : Result.Collect([.. repeats]);
    }

    // The kind is chosen by the factory, so exactly one number is present by construction. The counterparty must
    // be a customer.
    public static Result<Invoice> CreateSale(
        InvoiceId id,
        int sellNumber,
        DateTime issueDate,
        DateTime now,
        IReadOnlyCollection<InvoiceLine> lines,
        Person counterparty
    ) => Create(id, sellNumber, null, issueDate, now, lines, counterparty);

    // The counterparty must be a supplier.
    public static Result<Invoice> CreatePurchase(
        InvoiceId id,
        SupplierBuyNumber buyNumber,
        DateTime issueDate,
        DateTime now,
        IReadOnlyCollection<InvoiceLine> lines,
        Person counterparty
    ) => Create(id, null, buyNumber, issueDate, now, lines, counterparty);

    // Only the two factories above call this, each passing exactly one number.
    private static Result<Invoice> Create(
        InvoiceId id,
        int? sellNumber,
        SupplierBuyNumber? buyNumber,
        DateTime issueDate,
        DateTime now,
        IReadOnlyCollection<InvoiceLine> lines,
        Person counterparty
    )
    {
        // General (unplaced, the use case places it), and alone: with no lines there's nothing else to check.
        if (HasLines(lines) is Failure empty)
        {
            return empty;
        }

        IReadOnlyCollection<InvoiceLine> copiedLines = [.. lines.OrderBy(l => l.LineNumber)];
        GuardSequence(copiedLines);
        GuardParent(copiedLines, id);

        var isSale = sellNumber is not null;
        var checks = Result.Collect(
            ValidCounterparty(counterparty, isSale).Under(nameof(counterparty)),
            ValidIssueDate(issueDate, now).Under(nameof(issueDate)),
            NoDuplicates(copiedLines).Under(nameof(lines))
        );
        if (checks is Failure failure)
        {
            return failure;
        }

        Money net = Money.Zero;
        Money tax = Money.Zero;
        Money total = Money.Zero;

        foreach (var line in copiedLines)
        {
            net += line.Net;
            tax += line.Tax;
            total += line.Total;
        }

        var snapshot = new InvoiceSnapshot
        {
            CounterpartyName = counterparty.Name.FullName,
            CounterpartyEmail = counterparty.Email?.Value,
            CounterpartyPhone = counterparty.Phone?.PhoneNumber,
        };

        return new Success<Invoice>(
            new Invoice(
                id,
                sellNumber,
                buyNumber,
                issueDate,
                counterparty.Id,
                net,
                tax,
                total,
                copiedLines,
                snapshot
            )
        );
    }
}
