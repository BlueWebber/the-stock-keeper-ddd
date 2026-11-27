using System.Linq.Expressions;
using TheStockKeeper.Application.Common;
using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Application.Products;

public sealed class ProductSummary : IProjectable<Product, ProductSummary>
{
    public required ProductId Id { get; init; }
    public required ProductName Name { get; init; }
    public required int QuantityInStorage { get; init; }
    public required Money SellPrice { get; init; }
    public ProductNote? Note { get; init; }
    public DateOnly? LastRestock { get; init; }
    public DateOnly? NextRestock { get; init; }
    public required uint Version { get; init; }
    public static Expression<Func<Product, ProductSummary>> Projection =>
        p => new ProductSummary
        {
            Id = p.Id,
            Name = p.Name,
            QuantityInStorage = p.QuantityInStorage,
            SellPrice = p.SellPrice,
            Note = p.Note,
            LastRestock = p.LastRestock,
            NextRestock = p.NextRestock,
            Version = p.Version,
        };

    public static ProductSummary From(Product product) =>
        Projections<Product, ProductSummary>.Map(product);
}
