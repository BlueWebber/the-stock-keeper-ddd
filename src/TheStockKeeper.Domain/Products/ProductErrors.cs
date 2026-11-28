using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Products;

public static class ProductErrors
{
    public static class Id
    {
        public static readonly Reason Empty = new("id.empty");
    }

    public static class Name
    {
        public static readonly Reason Required = new("name.required");
        public static readonly Reason TooLong = new(
            "name.tooLong",
            ("max", ProductName.MaxTrimmedLength)
        );
    }

    public static class Note
    {
        public static readonly Reason Required = new("note.required");
        public static readonly Reason TooLong = new(
            "note.tooLong",
            ("max", ProductNote.MaxTrimmedLength)
        );
    }

    public static class NextRestock
    {
        public static readonly Reason InThePast = new("nextRestock.inThePast");
    }

    public static class QuantityInStorage
    {
        public static readonly Reason Negative = new("quantityInStorage.negative");
    }

    // A stock movement's quantity (a sale, a purchase).
    public static class Quantity
    {
        public static readonly Reason NotPositive = new("quantity.notPositive");
    }
}
