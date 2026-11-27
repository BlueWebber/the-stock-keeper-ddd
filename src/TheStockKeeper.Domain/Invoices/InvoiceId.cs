using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Invoices;

public sealed record InvoiceId : IReconstitutable<InvoiceId, Guid>
{
    public Guid Value { get; }

    private InvoiceId()
    {
        Value = Guid.NewGuid();
    }

    public static InvoiceId FromStorage(Guid id)
    {
        return new InvoiceId(id);
    }

    private InvoiceId(Guid id)
    {
        Value = id;
    }

    public static InvoiceId New()
    {
        return new InvoiceId();
    }

    public static Result<InvoiceId> From(Guid id)
    {
        // rule: not empty
        if (id == Guid.Empty)
        {
            return new Rejected(InvoiceErrors.Id.Empty);
        }

        return new Success<InvoiceId>(new InvoiceId(id));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
