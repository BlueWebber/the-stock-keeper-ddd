using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Amendments;

public sealed record AmendmentId : IReconstitutable<AmendmentId, Guid>
{
    public Guid Value { get; }

    private AmendmentId()
    {
        Value = Guid.NewGuid();
    }

    public static AmendmentId FromStorage(Guid id)
    {
        return new AmendmentId(id);
    }

    private AmendmentId(Guid id)
    {
        Value = id;
    }

    public static AmendmentId New()
    {
        return new AmendmentId();
    }

    public static Result<AmendmentId> From(Guid id)
    {
        // rule: not empty
        if (id == Guid.Empty)
        {
            return new Rejected(AmendmentErrors.Id.Empty);
        }

        return new Success<AmendmentId>(new AmendmentId(id));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
