using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TheStockKeeper.Domain.People;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Infrastructure.Persistence.Converters;

internal sealed class PersonIdConverter()
    : ValueConverter<PersonId, Guid>(id => id.Value, value => PersonId.FromStorage(value));

internal sealed class ProductIdConverter()
    : ValueConverter<ProductId, Guid>(id => id.Value, value => ProductId.FromStorage(value));
