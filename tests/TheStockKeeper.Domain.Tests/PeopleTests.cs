using TheStockKeeper.Domain.People;
using static TheStockKeeper.Domain.Tests.Support.Outcome;

namespace TheStockKeeper.Domain.Tests;

public sealed class PeopleTests
{
    [Theory]
    [InlineData("01012345678", "01012345678")]
    [InlineData("010 1234 5678", "01012345678")] // spaces are the allowed separator
    [InlineData("+201012345678", "01012345678")] // Egypt's country code becomes the leading 0
    [InlineData("011 0000 0000", "01100000000")]
    [InlineData("012 0000 0000", "01200000000")]
    [InlineData("015 0000 0000", "01500000000")]
    public void Egyptian_mobile_numbers_are_normalized(string typed, string stored) =>
        Assert.Equal(stored, Value(PersonPhone.From(typed)).PhoneNumber);

    [Theory]
    [InlineData("", "phone.required")]
    [InlineData("010-1234-5678", "phone.disallowedCharacters { allowedSeparator = \" \" }")]
    [InlineData("+441012345678", "phone.disallowedCountryCode { allowed = \"+20\" }")]
    [InlineData("0101234567", "phone.disallowedLength { allowed = 11 }")]
    [InlineData("01312345678", "phone.disallowedProvider { allowed = \"010, 011, 012, 015\" }")]
    public void Phone_numbers_outside_the_rules_are_refused(string typed, string reason) =>
        Assert.Equal([$"(root): {reason}"], Issues(PersonPhone.From(typed)));

    [Fact]
    public void Emails_are_trimmed_and_lowercased() =>
        Assert.Equal("ana@example.com", Value(PersonEmail.Create("  Ana@Example.COM ")).Value);

    [Theory]
    [InlineData(" ", "email.required")]
    [InlineData("ana @example.com", "email.containsWhitespace")]
    [InlineData("ana.example.com", "email.notExactlyOneAt")]
    [InlineData("a@b@example.com", "email.notExactlyOneAt")]
    [InlineData("@example.com", "email.nothingBeforeAt")]
    [InlineData("ana@.example.com", "email.domainEdgeDot")]
    [InlineData("ana@example.com.", "email.domainEdgeDot")]
    [InlineData("ana@localhost", "email.domainWithoutDot")]
    public void Emails_outside_the_rules_are_refused(string typed, string code) =>
        Assert.Equal([$"(root): {code}"], Issues(PersonEmail.Create(typed)));

    [Fact]
    public void An_email_over_254_characters_is_refused() =>
        Assert.Equal(
            ["(root): email.tooLong { max = 254 }"],
            Issues(PersonEmail.Create(new string('a', 243) + "@example.com"))
        );

    [Fact]
    public void Names_are_trimmed() =>
        Assert.Equal("Ali Hassan", Value(PersonName.Create("  Ali Hassan ")).FullName);

    [Fact]
    public void A_name_is_measured_after_trimming()
    {
        Assert.Equal(128, Value(PersonName.Create($" {new string('a', 128)} ")).FullName.Length);
        Assert.Equal(
            ["(root): name.tooLong { max = 128 }"],
            Issues(PersonName.Create(new string('a', 129)))
        );
    }

    [Fact]
    public void A_blank_name_is_refused() =>
        Assert.Equal(["(root): name.required"], Issues(PersonName.Create("  ")));

    [Theory]
    [InlineData("Customer")]
    [InlineData("Supplier")]
    public void The_two_roles_are_known(string role) =>
        Assert.Equal(role, Value(PersonRole.From(role)).Value);

    [Theory]
    [InlineData("Employee")]
    [InlineData("customer")] // spelled exactly as the API documents it
    public void Any_other_role_is_refused(string role) =>
        Assert.Equal(
            ["(root): role.disallowedRole { allowed = \"Customer, Supplier\" }"],
            Issues(PersonRole.From(role))
        );

    [Fact]
    public void A_person_needs_an_email_or_a_phone() =>
        Assert.Equal(
            ["(root): person.mustHaveEmailOrPhone"],
            Issues(
                Person.Register(
                    Value(PersonName.Create("Ali")),
                    email: null,
                    phone: null,
                    note: null,
                    PersonRole.Customer
                )
            )
        );

    [Fact]
    public void Either_one_is_enough()
    {
        var name = Value(PersonName.Create("Ali"));
        Succeeded(
            Person.Register(
                name,
                Value(PersonEmail.Create("a@b.com")),
                null,
                null,
                PersonRole.Customer
            )
        );
        Succeeded(
            Person.Register(
                name,
                null,
                Value(PersonPhone.From("01012345678")),
                null,
                PersonRole.Supplier
            )
        );
    }

    private static void Succeeded<T>(Domain.Common.Results.Result<T> result)
        where T : notnull => Value(result);
}
