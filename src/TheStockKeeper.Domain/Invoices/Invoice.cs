using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.People;

namespace TheStockKeeper.Domain.Invoices;

/*
    InvoiceId: generated Guid, the identity (used in URLs and the API, hidden on screen)
    SellNumber: from document_counters 'sale' under a lock, gap-free, unique index (where not null)
    BuyNumber: the supplier's number as written on their invoice, not unique (suppliers may wrap)
    SellNumber XOR BuyNumber: exactly one is present; which one decides the kind (sale or purchase)
    IssueDate: DateTime, entered (frontend defaults to now), stored in UTC; must be ≤ server now + 5 minutes,
               otherwise refused with the server time as a parameter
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

    // Exactly one number: which one is present decides the kind (sale or purchase).
    private static Result ValidNumbers(int? sellNumber, SupplierBuyNumber? buyNumber)
    {
        if (sellNumber is not null && buyNumber is not null)
        {
            return new Rejected(InvoiceErrors.General.SellNumberWithBuyNumber);
        }
        if (sellNumber is null && buyNumber is null)
        {
            return new Rejected(InvoiceErrors.General.NoNumber);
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
            return new Rejected(InvoiceErrors.IssueDate.InTheFuture(now));
        }
        return new Success();
    }

    private static Result ValidSequence(IReadOnlyCollection<InvoiceLine> lines)
    {
        var seqNum = 1;
        foreach (var line in lines)
        {
            if (line.LineNumber != seqNum)
            {
                return new Rejected(InvoiceErrors.Lines.SequenceInconsistency(line.LineNumber));
            }
            seqNum++;
        }

        return new Success();
    }

    private static Result AllBelongToParent(
        IReadOnlyCollection<InvoiceLine> lines,
        InvoiceId parentId
    )
    {
        foreach (var line in lines)
        {
            if (line.ParentId != parentId)
            {
                return new Rejected(InvoiceErrors.Lines.WrongParentInvoice(line.LineNumber));
            }
        }
        return new Success();
    }

    // One item = one line.
    private static Result NoDuplicates(IReadOnlyCollection<InvoiceLine> lines)
    {
        if (
            lines.GroupBy(line => line.ProductId).FirstOrDefault(same => same.Count() > 1) is
            { } duplicate
        )
        {
            return new Rejected(InvoiceErrors.Lines.DuplicateProduct(duplicate.Key));
        }
        return new Success();
    }

    // Collect needs every part placed (R8), so each check is named after the line field it's about: under the
    // caller's Under(nameof(lines)) they land at lines.lineNumber, lines.parentId and lines.productId.
    private static Result ValidLines(IReadOnlyCollection<InvoiceLine> lines, InvoiceId parentId) =>
        Result.Collect(
            ValidSequence(lines).Under(nameof(InvoiceLine.LineNumber)),
            AllBelongToParent(lines, parentId).Under(nameof(InvoiceLine.ParentId)),
            NoDuplicates(lines).Under(nameof(InvoiceLine.ProductId))
        );

    public static Result<Invoice> Create(
        InvoiceId id,
        int? sellNumber,
        SupplierBuyNumber? buyNumber,
        DateTime issueDate,
        DateTime now,
        IReadOnlyCollection<InvoiceLine> lines,
        Person counterparty
    )
    {
        // General (unplaced, the use case places it): checked first, because the other checks need the kind.
        if (ValidNumbers(sellNumber, buyNumber) is Failure numbers)
        {
            return numbers;
        }

        IReadOnlyCollection<InvoiceLine> copiedLines = [.. lines.OrderBy(l => l.LineNumber)];

        var isSale = sellNumber is not null;
        var checks = Result.Collect(
            ValidCounterparty(counterparty, isSale).Under(nameof(counterparty)),
            ValidIssueDate(issueDate, now).Under(nameof(issueDate)),
            ValidLines(copiedLines, id).Under(nameof(lines))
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
