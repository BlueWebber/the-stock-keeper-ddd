using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.People;

public sealed record PersonName
{
    public const int MaxTrimmedLength = 128;
    public string FullName { get; }

    private PersonName(string fullName)
    {
        FullName = fullName;
    }

    public static Result<PersonName> Create(string fullName)
    {
        // rule: not empty
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return new Rejected(PersonErrors.Name.Required);
        }

        var stripped = fullName.Trim();

        // rule: max length
        if (stripped.Length > MaxTrimmedLength)
        {
            return new Rejected(PersonErrors.Name.TooLong);
        }

        return new Success<PersonName>(new PersonName(stripped));
    }
}
