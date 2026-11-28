using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Domain.Invoices;

public static class InvoiceErrors
{
    public static class General
    {
        public static readonly Reason NoLines = new("invoice.noLines");
    }

    public static class Counterparty
    {
        public static readonly Reason SellingToSupplier = new("counterparty.sellingToSupplier");
        public static readonly Reason BuyingFromCustomer = new("counterparty.buyingFromCustomer");
    }

    public static class IssueDate
    {
        // No server time as a parameter: every HTTP response carries a Date header, so the frontend compares its own
        // clock against that to tell the user their clock is off.
        public static readonly Reason InTheFuture = new("issueDate.inTheFuture");
    }

    public static class Quantity
    {
        public static readonly Reason NotPositive = new("quantity.notPositive");
    }

    public static class TaxRate
    {
        public static readonly Reason OutOfRange = new(
            "taxRate.outOfRange",
            ("min", InvoiceLine.MinTaxRate),
            ("max", InvoiceLine.MaxTaxRate)
        );
    }

    // A line's product: placed at lines.{n}.product.
    public static class Product
    {
        public static readonly Reason Archived = new("product.archived");

        // firstLine: the line number that already has this product.
        public static Reason Duplicate(int firstLine) =>
            new("product.duplicate", ("firstLine", firstLine));
    }

    public static class Id
    {
        public static readonly Reason Empty = new("id.empty");
    }

    public static class BuyNumber
    {
        public static readonly Reason Required = new("buyNumber.required");
        public static readonly Reason TooLong = new(
            "buyNumber.tooLong",
            ("max", SupplierBuyNumber.MaxTrimmedLength)
        );
    }
}
