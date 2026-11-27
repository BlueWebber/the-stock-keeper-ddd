using System.Linq.Expressions;
using TheStockKeeper.Application.Common;
using TheStockKeeper.Domain.People;

namespace TheStockKeeper.Application.People;

public sealed record PersonSummary : IProjectable<Person, PersonSummary>
{
    public required PersonId Id { get; init; }
    public required PersonName Name { get; init; }
    public PersonEmail? Email { get; init; }
    public PersonPhone? Phone { get; init; }
    public PersonNote? Note { get; init; }

    public static Expression<Func<Person, PersonSummary>> Projection { get; } =
        p => new PersonSummary
        {
            Id = p.Id,
            Name = p.Name,
            Email = p.Email,
            Phone = p.Phone,
            Note = p.Note,
        };

    // For a command's response: the row of the person it just saved, by the same mapping the table's query uses.
    internal static PersonSummary From(Person person) =>
        Projections<Person, PersonSummary>.Map(person);
}
