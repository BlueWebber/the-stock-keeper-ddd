using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Products;
using TheStockKeeper.Infrastructure.Persistence.Converters;

namespace TheStockKeeper.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasConversion<ProductIdConverter>();
        builder
            .Property(p => p.Name)
            .HasConversion(n => n.Name, value => ProductName.FromStorage(value));
        builder.Property(p => p.QuantityInStorage);
        // numeric(18, 2): whole piastres, exactly, as Money allows.
        builder
            .Property(p => p.BuyPrice)
            .HasConversion(b => b.Amount, value => Money.FromStorage(value))
            .HasPrecision(18, 2);
        builder
            .Property(p => p.SellPrice)
            .HasConversion(s => s.Amount, value => Money.FromStorage(value))
            .HasPrecision(18, 2);
        builder
            .Property(p => p.Note)
            .HasConversion(n => n!.Value, value => ProductNote.FromStorage(value));
        builder.Property(p => p.LastRestock);
        builder.Property(p => p.NextRestock);
        builder.Property(p => p.ArchivedAt);
        builder.Property<uint>("Version").IsRowVersion();
    }
}
