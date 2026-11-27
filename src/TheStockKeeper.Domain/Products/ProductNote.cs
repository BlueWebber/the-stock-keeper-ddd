using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Products;

public sealed record ProductNote : IReconstitutable<ProductNote, string>
{
    public const int MaxTrimmedLength = 256;
    public string Value { get; }

    private ProductNote(string note)
    {
        Value = note;
    }

    public static ProductNote FromStorage(string note)
    {
        return new ProductNote(note);
    }

    public static Result<ProductNote> Create(string note)
    {
        // rule: not empty
        if (string.IsNullOrWhiteSpace(note))
        {
            return new Rejected(ProductErrors.Note.Required);
        }

        var stripped = note.Trim();

        // rule: max length
        if (stripped.Length > MaxTrimmedLength)
        {
            return new Rejected(ProductErrors.Note.TooLong);
        }

        return new Success<ProductNote>(new ProductNote(stripped));
    }
}
