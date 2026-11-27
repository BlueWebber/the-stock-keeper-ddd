using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.People;

public sealed record PersonEmail : IReconstitutable<PersonEmail, string>
{
    public const int MaxTrimmedLength = 254;
    public string Value { get; }

    private PersonEmail(string email)
    {
        Value = email;
    }

    public static PersonEmail FromStorage(string email)
    {
        return new PersonEmail(email);
    }

    public override string ToString()
    {
        return Value;
    }

    public static Result<PersonEmail> Create(string email)
    {
        // rule: not empty
        if (string.IsNullOrWhiteSpace(email))
        {
            return new Rejected(PersonErrors.Email.Required);
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();

        // rule: max length
        if (normalizedEmail.Length > MaxTrimmedLength)
        {
            return new Rejected(PersonErrors.Email.TooLong);
        }

        // rule: no whitespaces
        if (normalizedEmail.Any(char.IsWhiteSpace))
        {
            return new Rejected(PersonErrors.Email.ContainsWhitespace);
        }

        // rule: exactly one @
        if (normalizedEmail.AsSpan().Count('@') is not 1)
        {
            return new Rejected(PersonErrors.Email.NotExactlyOneAt);
        }

        var splitEmail = normalizedEmail.Split("@");

        // rule: email handle exists
        if (splitEmail[0].Length is 0)
        {
            return new Rejected(PersonErrors.Email.NothingBeforeAt);
        }

        // rule: valid domain
        if (splitEmail[1].StartsWith('.') || splitEmail[1].EndsWith('.'))
        {
            return new Rejected(PersonErrors.Email.DomainEdgeDot);
        }

        // rule: is domain
        if (!splitEmail[1].Contains('.'))
        {
            return new Rejected(PersonErrors.Email.DomainWithoutDot);
        }

        return new Success<PersonEmail>(new PersonEmail(normalizedEmail));
    }
}
