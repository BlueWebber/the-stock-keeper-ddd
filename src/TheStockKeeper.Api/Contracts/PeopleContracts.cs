using System.ComponentModel.DataAnnotations;
using TheStockKeeper.Application.People;

namespace TheStockKeeper.Api.Contracts;

public sealed record GetPeopleRequest
{
    [Required]
    public string Role { get; init; } = "";

    [Range(1, int.MaxValue)]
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
