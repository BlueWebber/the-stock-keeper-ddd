/*
Person:
Name
Phone
Email
Detail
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
    public PersonRole Role { get;}

    private Person(PersonId id, PersonName name, PersonEmail? email, PersonPhone? phone, PersonRole role) : base(id)
    {
        Name = name;
        Email = email;
        Phone = phone;
        Role = role;
    }

    public static Result<Person> Register(PersonName name, PersonEmail? email, PersonPhone? phone, PersonRole role)
    {
        if (email is null && phone is null)
        {
            return new Rejected(PersonErrors.General.NoEmailNorPhone);
        }
        var person = new Person(PersonId.New(), name, email, phone, role);
        return new Success<Person>(person);
    }
}
