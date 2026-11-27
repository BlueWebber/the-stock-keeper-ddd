using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TheStockKeeper.Domain.Common;

namespace TheStockKeeper.Infrastructure.Persistence.Converters;

internal sealed class MoneyConverter : ValueConverter<Money, decimal>
{
    // numeric(18, 2): whole piastres, exactly, as Money allows.
    public MoneyConverter()
        : base(
            m => m.Amount,
            m => Money.FromStorage(m),
            new ConverterMappingHints(precision: 18, scale: 2)
        ) { }
}
