using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Invoices;

public sealed record SupplierBuyNumber : IReconstitutable<SupplierBuyNumber, string>
{
    public const int MaxTrimmedLength = 64;
    public string Value { get; }

    private SupplierBuyNumber(string number)
    {
        Value = number;
    }

    public static SupplierBuyNumber FromStorage(string number)
    {
        return new SupplierBuyNumber(number);
    }

    public static Result<SupplierBuyNumber> Create(string number)
    {
        // rule: not empty
        if (string.IsNullOrWhiteSpace(number))
        {
            return new Rejected(InvoiceErrors.BuyNumber.Required);
        }

        var stripped = number.Trim();

        // rule: max length
        if (stripped.Length > MaxTrimmedLength)
        {
            return new Rejected(InvoiceErrors.BuyNumber.TooLong);
        }

        return new Success<SupplierBuyNumber>(new SupplierBuyNumber(stripped));
    }
}
