using System.ComponentModel.DataAnnotations;
using TheStockKeeper.Api.Errors;
using TheStockKeeper.Application.People;

namespace TheStockKeeper.Api.Contracts;

public sealed record GetPeopleRequest
{
    [Required(ErrorMessage = RequestErrors.Required)]
    public string Role { get; init; } = "";

    // 1-based. A page below 1 is refused by the handler (page.lessThanOne, a 422 with its own code).
    public int Page { get; init; } = 1;
}

// to be inherited from for extended person information
public sealed record PersonSummaryResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? Note { get; init; }

    public static PersonSummaryResponse From(PersonSummary summary)
    {
        return new PersonSummaryResponse
        {
            Id = summary.Id.Value,
            Name = summary.Name.FullName,
            Email = summary.Email?.Value,
            Phone = summary.Phone?.PhoneNumber,
            Note = summary.Note?.Value,
        };
    }
}

public sealed record RegisterPersonRequest
{
    [Required(ErrorMessage = RequestErrors.Required)]
    public string Name { get; init; } = "";
    public string? Email { get; }
    public string? Phone { get; }
    public string? Note { get; }

    [Required(ErrorMessage = RequestErrors.Required)]
    public string Role { get; init; } = "";

    // Contract rule: blank or whitespace text means "not sent". The deserializer calls this constructor (matching the
    // JSON names), so the normalized values are what validation and the controller see.
    public RegisterPersonRequest(string? email, string? phone, string? note)
    {
        Email = NullIfBlank(email);
        Phone = NullIfBlank(phone);
        Note = NullIfBlank(note);
    }

    private static string? NullIfBlank(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text;
}
