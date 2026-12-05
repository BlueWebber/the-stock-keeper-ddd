using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TheStockKeeper.Api.Errors;
using TheStockKeeper.Application.Invoices;
using TheStockKeeper.Application.Time;

namespace TheStockKeeper.Api.Contracts;

public sealed record GetInvoicesRequest
{
    // 1-based. A page below 1 is refused by the handler (page.lessThanOne, a 422 with its own code).
    public int Page { get; init; } = 1;
}

public sealed record InvoiceSummaryResponse
{
    public required Guid Id { get; init; }

    // Exactly one of the two: a sale has our SellNumber, a purchase the supplier's BuyNumber.
    public int? SellNumber { get; init; }
    public string? BuyNumber { get; init; }

    // Cairo wall-clock time, no offset: the same form the requests take.
    public required DateTime IssueDate { get; init; }
    public required string CounterpartyName { get; init; }
    public required decimal Net { get; init; }
    public required decimal Tax { get; init; }
    public required decimal Total { get; init; }

    public static InvoiceSummaryResponse From(InvoiceSummary summary, ILocalTimeProvider time)
    {
        return new InvoiceSummaryResponse
        {
            Id = summary.Id.Value,
            SellNumber = summary.SellNumber,
            BuyNumber = summary.BuyNumber?.Value,
            IssueDate = time.ToLocal(summary.IssueDate),
            CounterpartyName = summary.CounterpartyName,
            Net = summary.Net.Amount,
            Tax = summary.Tax.Amount,
            Total = summary.Total.Amount,
        };
    }
}

public sealed record LastIssuedResponse
{
    public required int LastIssued { get; init; }
}

// Sales and purchases have their own endpoints and forms, so their own request types: each takes only what its
// form has. Unknown fields are refused (400), not ignored: a client sending a sale line's unitPrice or a sale's buyNumber
// is a bug that would otherwise issue something nobody typed.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record IssueSaleLineRequest
{
    [Required(ErrorMessage = RequestErrors.Required)]
    public Guid? Product { get; init; }

    // The version the product list returned, sent back unchanged.
    [Required(ErrorMessage = RequestErrors.Required)]
    public uint? Version { get; init; }

    [Required(ErrorMessage = RequestErrors.Required)]
    public int? Quantity { get; init; }

    // Absent means no discount.
    public decimal? Discount { get; init; }

    // A fraction: 0.14 is 14%.
    [Required(ErrorMessage = RequestErrors.Required)]
    public decimal? TaxRate { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record IssuePurchaseLineRequest
{
    [Required(ErrorMessage = RequestErrors.Required)]
    public Guid? Product { get; init; }

    [Required(ErrorMessage = RequestErrors.Required)]
    public uint? Version { get; init; }

    [Required(ErrorMessage = RequestErrors.Required)]
    public int? Quantity { get; init; }

    // The supplier's price, typed from their invoice.
    [Required(ErrorMessage = RequestErrors.Required)]
    public decimal? UnitPrice { get; init; }

    public decimal? Discount { get; init; }

    [Required(ErrorMessage = RequestErrors.Required)]
    public decimal? TaxRate { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record IssueSaleRequest
{
    [Required(ErrorMessage = RequestErrors.Required)]
    public Guid? Counterparty { get; init; }

    // Cairo wall-clock time without an offset (2026-11-27T14:30:00); one with an offset or Z is refused.
    [Required(ErrorMessage = RequestErrors.Required)]
    [LocalTime(ErrorMessage = RequestErrors.OffsetNotAllowed)]
    public DateTime? IssueDate { get; init; }

    // From GET invoices/last-issued when the draft opened.
    [Required(ErrorMessage = RequestErrors.Required)]
    public int? LastIssued { get; init; }

    [Required(ErrorMessage = RequestErrors.Required)]
    public IReadOnlyList<IssueSaleLineRequest> Lines { get; init; } = [];
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record IssuePurchaseRequest
{
    [Required(ErrorMessage = RequestErrors.Required)]
    public Guid? Counterparty { get; init; }

    [Required(ErrorMessage = RequestErrors.Required)]
    [LocalTime(ErrorMessage = RequestErrors.OffsetNotAllowed)]
    public DateTime? IssueDate { get; init; }

    // The supplier's invoice number. Required: a blank one is refused, never read as "a sale".
    [Required(ErrorMessage = RequestErrors.Required)]
    public string BuyNumber { get; init; } = "";

    [Required(ErrorMessage = RequestErrors.Required)]
    public int? LastIssued { get; init; }

    [Required(ErrorMessage = RequestErrors.Required)]
    public IReadOnlyList<IssuePurchaseLineRequest> Lines { get; init; } = [];
}
