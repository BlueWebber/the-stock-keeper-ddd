using System.ComponentModel.DataAnnotations;
using TheStockKeeper.Api.Errors;
using TheStockKeeper.Application.Invoices;

namespace TheStockKeeper.Api.Contracts;

public sealed record GetInvoicesRequest
{
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;
}

public sealed record InvoiceSummaryResponse
{
    public required Guid Id { get; init; }

    // Exactly one of the two: a sale has our SellNumber, a purchase the supplier's BuyNumber.
    public int? SellNumber { get; init; }
    public string? BuyNumber { get; init; }
    public required DateTime IssueDate { get; init; }
    public required string CounterpartyName { get; init; }
    public required decimal Net { get; init; }
    public required decimal Tax { get; init; }
    public required decimal Total { get; init; }

    public static InvoiceSummaryResponse From(InvoiceSummary summary)
    {
        return new InvoiceSummaryResponse
        {
            Id = summary.Id.Value,
            SellNumber = summary.SellNumber,
            BuyNumber = summary.BuyNumber?.Value,
            IssueDate = summary.IssueDate,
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

public sealed record IssueInvoiceLineRequest
{
    [Required(ErrorMessage = RequestErrors.Required)]
    public Guid? ProductId { get; init; }

    // The version the product list returned, sent back unchanged.
    [Required(ErrorMessage = RequestErrors.Required)]
    public uint? Version { get; init; }

    [Required(ErrorMessage = RequestErrors.Required)]
    public int? Quantity { get; init; }

    // Purchases only (the supplier's price); a sale uses the product's sell price.
    public decimal? UnitPrice { get; init; }

    // Absent means no discount.
    public decimal? Discount { get; init; }

    // A fraction: 0.14 is 14%.
    [Required(ErrorMessage = RequestErrors.Required)]
    public decimal? TaxRate { get; init; }
}

public sealed record IssueInvoiceRequest
{
    [Required(ErrorMessage = RequestErrors.Required)]
    public Guid? CounterpartyId { get; init; }

    // ISO 8601 with an offset (2026-11-27T14:30:00+02:00), so the conversion to UTC is unambiguous.
    [Required(ErrorMessage = RequestErrors.Required)]
    public DateTimeOffset? IssueDate { get; init; }

    // Present for a purchase (the supplier's invoice number), absent for a sale.
    public string? BuyNumber { get; init; }

    // From GET invoices/last-issued when the draft opened.
    [Required(ErrorMessage = RequestErrors.Required)]
    public int? LastIssued { get; init; }

    [Required(ErrorMessage = RequestErrors.Required)]
    public IReadOnlyList<IssueInvoiceLineRequest> Lines { get; init; } = [];

    // Contract rule: a blank buy number means "not sent", i.e. a sale.
    public IssueInvoiceRequest(string? buyNumber)
    {
        BuyNumber = string.IsNullOrWhiteSpace(buyNumber) ? null : buyNumber;
    }
}
