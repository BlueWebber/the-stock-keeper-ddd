using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Application.Invoices;

public static class InvoiceApplicationErrors
{
    public static readonly Reason PageLessThanOne = new("page.lessThanOne");

    // A wall-clock time that never happened in Cairo: skipped when the clocks went forward (summer time).
    public static readonly Reason IssueDateSkipped = new("issueDate.skippedByClockChange");

    // A product changed (price, name, stock...) since the draft loaded it: refresh the draft's products.
    public static readonly Reason StaleProducts = new("invoice.staleProducts");

    // Another invoice was issued since the draft opened (a double submit, or a second tab). The parameter is the
    // current value, so the frontend can tell the user and refresh.
    public static Reason StaleDraft(int lastIssued) =>
        new("invoice.staleDraft", ("lastIssued", lastIssued));
}
