using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Invoices;

public static class InvoiceErrors
{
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
