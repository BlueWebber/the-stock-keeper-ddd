using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.People;

public static class PersonErrors
{
    public static class General
    {
        public static readonly Reason NoEmailNorPhone = new("person.mustHaveEmailOrPhone");
    }

    public static class Id
    {
        public static readonly Reason Empty = new("personId.empty");
    }

    public static class Name
    {
        public static readonly Reason Required = new("personName.required");
        public static readonly Reason TooLong = new(
            "personName.tooLong",
            ("max", PersonName.MaxTrimmedLength)
        );
    }

    public static class Note
    {
        public static readonly Reason Required = new("personNote.required");
        public static readonly Reason TooLong = new(
            "personNote.tooLong",
            ("max", PersonNote.MaxTrimmedLength)
        );
    }

    public static class Email
    {
        public static readonly Reason Required = new("email.required");
        public static readonly Reason TooLong = new(
            "email.tooLong",
            ("max", PersonEmail.MaxTrimmedLength)
        );
        public static readonly Reason ContainsWhitespace = new("email.containsWhitespace");
        public static readonly Reason NotExactlyOneAt = new("email.notExactlyOneAt");
        public static readonly Reason NothingBeforeAt = new("email.nothingBeforeAt");
        public static readonly Reason DomainEdgeDot = new("email.domainEdgeDot");
        public static readonly Reason DomainWithoutDot = new("email.domainWithoutDot");
    }

    public static class Phone
    {
        public static readonly Reason Required = new("phone.required");
        public static readonly Reason DisallowedCountryCode = new(
            "phone.disallowedCountryCode",
            ("allowed", PersonPhone.AllowedCountryCode)
        );
        public static readonly Reason DisallowedProvider = new(
            "phone.disallowedProvider",
            ("allowed", string.Join(", ", PersonPhone.ValidPrefixes))
        );

        public static readonly Reason DisallowedCharacters = new(
            "phone.disallowedCharacters",
            ("allowedSeparator", PersonPhone.AllowedSeparator)
        );

        public static readonly Reason DisallowedLength = new(
            "phone.disallowedLength",
            ("allowed", PersonPhone.NormalizedLength)
        );
    }

    public static class Role
    {
        public static readonly Reason DisallowedRole = new(
            "role.disallowedRole",
            ("allowed", string.Join(", ", PersonRole.All.Select(r => r.Value)))
        );
    }
}
