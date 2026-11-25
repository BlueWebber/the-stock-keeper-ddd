using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.People;

public sealed record PersonId : IReconstitutable<PersonId, Guid>
{
    public Guid Value { get; }

    private PersonId()
    {
        Value = Guid.NewGuid();
    }

    public static PersonId FromStorage(Guid id)
    {
        return new PersonId(id);
    }

    private PersonId(Guid id)
    {
        Value = id;
    }

    public static PersonId New()
    {
        return new PersonId();
    }

    public static Result<PersonId> From(Guid id)
    {
        // rule: not empty
        if (id == Guid.Empty)
        {
            return new Rejected(PersonErrors.Id.Empty);
        }

        return new Success<PersonId>(new PersonId(id));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
