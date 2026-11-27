using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Domain.Invoices;

public static class InvoiceErrors
{
    public static class General
    {
        public static readonly Reason SellNumberWithBuyNumber = new(
            "invoice.sellNumberWithBuyNumber"
        );
        public static readonly Reason NoNumber = new("invoice.noNumber");
    }

    public static class Counterparty
    {
        public static readonly Reason SellingToSupplier = new("counterparty.sellingToSupplier");
        public static readonly Reason BuyingFromCustomer = new("counterparty.buyingFromCustomer");
    }

    public static class IssueDate
    {
        // The server's time travels with the refusal, so the frontend can tell the user their clock is off.
        public static Reason InTheFuture(DateTime now) =>
            new("issueDate.inTheFuture", ("serverTime", now.ToString("O")));
    }

    public static class LineNumber
    {
        public static readonly Reason NotPositive = new("lineNumber.notPositive");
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

    public static class ProductId
    {
        public static readonly Reason Archived = new("productId.archived");
    }

    // Placed at lines.lineNumber, lines.parentId and lines.productId (see Invoice.ValidLines), so each code starts
    // with the field it's about.
    public static class Lines
    {
        public static Reason SequenceInconsistency(int lineNumber) =>
            new("lineNumber.outOfSequence", ("lineNumber", lineNumber));

        public static Reason WrongParentInvoice(int lineNumber) =>
            new("parentId.wrongInvoice", ("lineNumber", lineNumber));

        public static Reason DuplicateProduct(Products.ProductId productId) =>
            new("productId.duplicate", ("productId", productId.ToString()));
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
