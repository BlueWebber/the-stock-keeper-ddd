using TheStockKeeper.Domain.People;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TheStockKeeper.Infrastructure.Persistence.Converters;

internal sealed class PersonIdConverter()
    : ValueConverter<PersonId, Guid>(
        id => id.Value,
        value => PersonId.From(value).Expect("a stored person ID should be valid")
    );