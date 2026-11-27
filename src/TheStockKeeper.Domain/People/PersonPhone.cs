using System.Collections.Immutable;
using System.Text.RegularExpressions;
using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.People;

public sealed partial record PersonPhone : IReconstitutable<PersonPhone, string>
{
    public const int NormalizedLength = 11;
    public const string AllowedCountryCode = "+20";
    public static readonly ImmutableArray<string> ValidPrefixes = ["010", "011", "012", "015"];

    public const string AllowedSeparator = " ";

    public string PhoneNumber { get; }

    private PersonPhone(string normalizedPhoneNumber)
    {
        PhoneNumber = normalizedPhoneNumber;
    }

    public static PersonPhone FromStorage(string phone)
    {
        return new PersonPhone(phone);
    }

    public static Result<PersonPhone> From(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return new Rejected(PersonErrors.Phone.Required);
        }

        var normalizedPhone = phone.Replace(AllowedSeparator, "");

        if (!DigitsOnlyRegex.IsMatch(normalizedPhone))
        {
            return new Rejected(PersonErrors.Phone.DisallowedCharacters);
        }

        if (normalizedPhone.StartsWith('+'))
        {
            if (!normalizedPhone.StartsWith(AllowedCountryCode, StringComparison.Ordinal))
            {
                return new Rejected(PersonErrors.Phone.DisallowedCountryCode);
            }

            normalizedPhone = normalizedPhone[2..]; // "+201X..." -> "01X..."
        }

        if (normalizedPhone.Length is not NormalizedLength)
        {
            return new Rejected(PersonErrors.Phone.DisallowedLength);
        }

        if (!ValidPrefixes.Any(p => normalizedPhone.StartsWith(p, StringComparison.Ordinal)))
        {
            return new Rejected(PersonErrors.Phone.DisallowedProvider);
        }

        return new Success<PersonPhone>(new PersonPhone(normalizedPhone));
    }

    [GeneratedRegex(@"^\+?[0-9]+$")]
    private static partial Regex DigitsOnlyRegex { get; }
}
