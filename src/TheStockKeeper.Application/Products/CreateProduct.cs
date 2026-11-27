using TheStockKeeper.Application.Common;
using TheStockKeeper.Application.Time;
using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Application.Products;

public sealed record CreateProductCommand
{
    public required string Name { get; init; }
    public required int QuantityInStorage { get; init; }
    public required decimal BuyPrice { get; init; }
    public required decimal SellPrice { get; init; }
    public string? Note { get; init; }
    public DateOnly? NextRestock { get; init; }
}

public sealed class CreateProductHandler(
    IProductRepository productRepository,
    ILocalTimeProvider timeProvider,
    IUnitOfWork unitOfWork
)
{
    public async Task<Result<ProductSummary>> HandleAsync(
        CreateProductCommand command,
        CancellationToken ct
    )
    {
        var parsed = Result.Collect(
            ProductName.Create(command.Name).Under(nameof(command.Name)),
            Money.Of(command.BuyPrice).Under(nameof(command.BuyPrice)),
            Money.Of(command.SellPrice).Under(nameof(command.SellPrice)),
            Result.Optional(command.Note, ProductNote.Create).Under(nameof(command.Note))
        );

        if (parsed is not Success parseSuccess)
        {
            return parsed.GetFailure();
        }

        var name = parseSuccess.GetResult<ProductName>(nameof(command.Name));
        var buyPrice = parseSuccess.GetResult<Money>(nameof(command.BuyPrice));
        var sellPrice = parseSuccess.GetResult<Money>(nameof(command.SellPrice));
        var note = parseSuccess.GetResult<Optional<ProductNote>>(nameof(command.Note));

        var create = Product.Create(
            name,
            command.QuantityInStorage,
            buyPrice,
            sellPrice,
            note,
            timeProvider.Today(),
            command.NextRestock
        );

        if (create is not Success<Product> { Content: var product })
        {
            return create.AsGeneralUnlessNamed().GetFailure();
        }

        productRepository.Add(product);

        if (await unitOfWork.SaveChangesAsync(ct) is Failure failure)
        {
            return failure.AsGeneral();
        }

        return new Success<ProductSummary>(ProductSummary.From(product));
    }
}
