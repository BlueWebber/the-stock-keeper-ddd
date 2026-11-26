using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.People;

public sealed record PersonNote : IReconstitutable<PersonNote, string>
{
    public const int MaxTrimmedLength = 256;
    public string Value { get; }

    private PersonNote(string note)
    {
        Value = note;
    }

    public static PersonNote FromStorage(string note)
    {
        return new PersonNote(note);
    }

    public static Result<PersonNote> Create(string note)
    {
        // rule: not empty
        if (string.IsNullOrWhiteSpace(note))
        {
            return new Rejected(PersonErrors.Note.Required);
        }

        var stripped = note.Trim();

        // rule: max length
        if (stripped.Length > MaxTrimmedLength)
        {
            return new Rejected(PersonErrors.Note.TooLong);
        }

        return new Success<PersonNote>(new PersonNote(stripped));
    }
}
