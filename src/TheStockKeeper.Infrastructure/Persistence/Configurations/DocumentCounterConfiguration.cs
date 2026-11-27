using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheStockKeeper.Infrastructure.Persistence.Counters;

namespace TheStockKeeper.Infrastructure.Persistence.Configurations;

internal sealed class DocumentCounterConfiguration : IEntityTypeConfiguration<DocumentCounterRow>
{
    public void Configure(EntityTypeBuilder<DocumentCounterRow> builder)
    {
        builder.ToTable("DocumentCounters");
        builder.HasKey(c => c.Kind);
        builder.Property(c => c.Last);
        // the rows exist from the first migration on: nothing ever inserts a counter
        builder.HasData(
            new DocumentCounterRow { Kind = DocumentCounters.InvoiceKind, Last = 0 },
            new DocumentCounterRow { Kind = DocumentCounters.SaleKind, Last = 0 },
            new DocumentCounterRow { Kind = DocumentCounters.AmendmentKind, Last = 0 }
        );
    }
}
