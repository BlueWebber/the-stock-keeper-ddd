using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Invoices;
using TheStockKeeper.Domain.Products;
using TheStockKeeper.Infrastructure.Persistence.Converters;

namespace TheStockKeeper.Infrastructure.Persistence.Configurations;

internal sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ToTable("InvoiceLines");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).HasConversion<InvoiceLineIdConverter>();
        builder.Property(l => l.LineNumber);
        builder.Property(l => l.ProductId).HasConversion<ProductIdConverter>();
        // products are archived, never deleted
        builder
            .HasOne<Product>()
            .WithMany()
            .HasForeignKey(l => l.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        // Sno is unique per invoice; one item = one line
        builder.HasIndex(l => new { l.ParentId, l.LineNumber }).IsUnique();
        builder.HasIndex(l => new { l.ParentId, l.ProductId }).IsUnique();
        builder.Property(l => l.Quantity);
        builder.Property(l => l.UnitPrice).HasConversion<MoneyConverter>();
        builder.Property(l => l.Discount).HasConversion<MoneyConverter>();
        // a fraction with 4 decimals: 0.14 (14%), 0.125 (12.5%)
        builder.Property(l => l.TaxRate).HasPrecision(5, 4);
        builder.Property(l => l.Gross).HasConversion<MoneyConverter>();
        builder.Property(l => l.Net).HasConversion<MoneyConverter>();
        builder.Property(l => l.Tax).HasConversion<MoneyConverter>();
        builder.Property(l => l.Total).HasConversion<MoneyConverter>();
        builder.ComplexProperty(i => i.Snapshot, snapshot => snapshot.ToJson());

        builder.Property<uint>("Version").IsRowVersion();
    }
}
