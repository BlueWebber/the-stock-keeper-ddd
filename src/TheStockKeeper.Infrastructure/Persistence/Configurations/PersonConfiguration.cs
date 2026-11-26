using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheStockKeeper.Domain.People;
using TheStockKeeper.Infrastructure.Persistence.Converters;

namespace TheStockKeeper.Infrastructure.Persistence.Configurations;

internal sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("People");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasConversion<PersonIdConverter>();
        builder
            .Property(p => p.Name)
            .HasConversion(name => name.FullName, value => PersonName.FromStorage(value));
        builder
            .Property(p => p.Email)
            .HasConversion(email => email!.Value, value => PersonEmail.FromStorage(value));
        builder
            .Property(p => p.Phone)
            .HasConversion(phone => phone!.PhoneNumber, value => PersonPhone.FromStorage(value));
        builder
            .Property(p => p.Role)
            .HasConversion(role => role.Value, value => PersonRole.FromStorage(value));
        builder
            .Property(p => p.Note)
            .HasConversion(note => note!.Value, value => PersonNote.FromStorage(value));
        builder.Property<uint>("Version").IsRowVersion();
    }
}
