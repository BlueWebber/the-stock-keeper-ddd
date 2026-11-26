/*
Person:
Name
Phone
Email
Note
Role
*/

using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.People;

public class Person : AggregateRoot<PersonId>
{
    public PersonName Name { get; }
    public PersonEmail? Email { get; }
    public PersonPhone? Phone { get; }
    public PersonRole Role { get; }

    public PersonNote? Note { get; }

    private Person(
        PersonId id,
        PersonName name,
        PersonEmail? email,
        PersonPhone? phone,
        PersonNote? note,
        PersonRole role
    )
        : base(id)
    {
        Name = name;
        Email = email;
        Phone = phone;
        Role = role;
        Note = note;
    }

    public static Result<Person> Register(
        PersonName name,
        PersonEmail? email,
        PersonPhone? phone,
        PersonNote? note,
        PersonRole role
    )
    {
        if (email is null && phone is null)
        {
            return new Rejected(PersonErrors.General.NoEmailNorPhone);
        }
        var person = new Person(PersonId.New(), name, email, phone, note, role);
        return new Success<Person>(person);
    }
}
