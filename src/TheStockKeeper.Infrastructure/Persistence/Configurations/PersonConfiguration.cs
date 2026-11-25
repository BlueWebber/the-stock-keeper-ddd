using TheStockKeeper.Domain.People;
using TheStockKeeper.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TheStockKeeper.Infrastructure.Persistence.Configurations;

internal sealed class BookConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasConversion<PersonIdConverter>();
        builder.Property(p => p.Name).HasConversion(
            name => name.FullName,
            value => PersonName.Create(value).Expect("a stored name should be valid")
        );
        builder
            .Property(p => p.Email).HasConversion(
                email => email!.Value,
                value => PersonEmail.Create(value).Expect("a stored email should be valid")
            );
        builder.Property(p => p.Phone).HasConversion(
            phone => phone!.PhoneNumber, 
            value => PersonPhone.From(value).Expect("a stored phone number should be valid")
        );
        builder.Property(p => p.Role).HasConversion(
            role => role.Value,
            value => PersonRole.From(value).Expect("a stored role should be valid")
        );
    }
}
