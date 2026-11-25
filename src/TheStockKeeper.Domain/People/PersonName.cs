using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.Common;

namespace TheStockKeeper.Domain.People;

public sealed record PersonName : IReconstitutable<PersonName, string>
{
    public const int MaxTrimmedLength = 128;
    public string FullName { get; }

    private PersonName(string fullName)
    {
        FullName = fullName;
    }

    public static PersonName FromStorage(string name)
    {
        return new PersonName(name);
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
