using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Application.Invoices;

public static class InvoiceApplicationErrors
{
    public static readonly Reason PageLessThanOne = new("page.lessThanOne");

    // A purchase line's price is typed from the supplier's invoice; a sale line takes the product's sell price.
    public static readonly Reason UnitPriceRequired = new("unitPrice.required");

    // The product changed (price, name, stock...) since the draft loaded it: refresh the draft's products.
    public static readonly Reason StaleProduct = new("version.stale");

    // Another invoice was issued since the draft opened (a double submit, or a second tab). The parameter is the
    // current value, so the frontend can tell the user and refresh.
    public static Reason StaleDraft(int lastIssued) =>
        new("invoice.staleDraft", ("lastIssued", lastIssued));
}
