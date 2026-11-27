using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TheStockKeeper.Domain.Invoices;
using TheStockKeeper.Domain.People;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Infrastructure.Persistence.Converters;

internal sealed class PersonIdConverter()
    : ValueConverter<PersonId, Guid>(id => id.Value, value => PersonId.FromStorage(value));

internal sealed class ProductIdConverter()
    : ValueConverter<ProductId, Guid>(id => id.Value, value => ProductId.FromStorage(value));

internal sealed class InvoiceIdConverter()
    : ValueConverter<InvoiceId, Guid>(id => id.Value, value => InvoiceId.FromStorage(value));

internal sealed class InvoiceLineIdConverter()
    : ValueConverter<InvoiceLineId, Guid>(
        id => id.Value,
        value => InvoiceLineId.FromStorage(value)
    );
