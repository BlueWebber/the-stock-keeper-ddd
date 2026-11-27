using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Invoices;
using TheStockKeeper.Infrastructure.Persistence.Converters;

namespace TheStockKeeper.Infrastructure.Persistence.Configurations;

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasConversion<InvoiceIdConverter>();
        builder.Property(i => i.SellNumber);
        // gap-free sale numbers: unique among sales (purchases have none)
        builder
            .HasIndex(i => i.SellNumber)
            .IsUnique()
            .HasFilter("\"SellNumber\" IS NOT NULL");
        builder
            .Property(i => i.BuyNumber)
            .HasConversion(b => b!.Value, value => SupplierBuyNumber.FromStorage(value));
        builder.Property(i => i.IssueDate);
        builder.Property(i => i.CounterpartyId).HasConversion<PersonIdConverter>();
        builder.Property(i => i.Net).HasConversion<MoneyConverter>();
        builder.Property(i => i.Tax).HasConversion<MoneyConverter>();
        builder.Property(i => i.Total).HasConversion<MoneyConverter>();
        builder.ComplexProperty(i => i.Snapshot, snapshot => snapshot.ToJson());
        builder
            .HasMany(i => i.Lines)
            .WithOne()
            .HasForeignKey(l => l.ParentId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
        // the lines live in a private field; the repository loads them ordered by LineNumber
        builder.Navigation(i => i.Lines).HasField("_lines");
        builder.Property<uint>("Version").IsRowVersion();
    }
}
