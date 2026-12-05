using System.ComponentModel.DataAnnotations;
using TheStockKeeper.Api.Errors;
using TheStockKeeper.Application.Products;

namespace TheStockKeeper.Api.Contracts;

public sealed record GetProductsRequest
{
    // 1-based. A page below 1 is refused by the handler (page.lessThanOne, a 422 with its own code).
    public int Page { get; init; } = 1;
}

public sealed record ProductSummaryResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required int QuantityInStorage { get; init; }
    public required decimal SellPrice { get; init; }
    public string? Note { get; init; }
    public DateOnly? LastRestock { get; init; }
    public DateOnly? NextRestock { get; init; }

    // Opaque: an invoice draft sends it back unchanged with each line, so the server can refuse a stale draft.
    public required uint Version { get; init; }

    public static ProductSummaryResponse From(ProductSummary summary)
    {
        return new ProductSummaryResponse
        {
            Id = summary.Id.Value,
            Name = summary.Name.Name,
            QuantityInStorage = summary.QuantityInStorage,
            SellPrice = summary.SellPrice.Amount,
            Note = summary.Note?.Value,
            LastRestock = summary.LastRestock,
            NextRestock = summary.NextRestock,
            Version = summary.Version,
        };
    }
}

public sealed record CreateProductRequest
{
    [Required(ErrorMessage = RequestErrors.Required)]
    public string Name { get; init; } = "";

    // Absent means none in storage yet: the controller maps it to 0. (Not in the constructor: the deserializer binds a
    // constructor parameter only to a property of the same name AND type, and the domain wants an int.)
    public int? QuantityInStorage { get; init; }

    // Value types: nullable + [Required], so a missing price is a 400 under its field instead of a silent 0.
    [Required(ErrorMessage = RequestErrors.Required)]
    public decimal? SellPrice { get; init; }

    public string? Note { get; }

    // "yyyy-MM-dd"; absent means no restock planned.
    public DateOnly? NextRestock { get; init; }

    // Contract rule: a blank note means "not sent". The deserializer calls this constructor (matching the JSON name),
    // so validation and the controller see the translated value.
    public CreateProductRequest(string? note)
    {
        Note = string.IsNullOrWhiteSpace(note) ? null : note;
    }
}
