using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Invoices;

public sealed record InvoiceLineId : IReconstitutable<InvoiceLineId, Guid>
{
    public Guid Value { get; }

    private InvoiceLineId()
    {
        Value = Guid.NewGuid();
    }

    public static InvoiceLineId FromStorage(Guid id)
    {
        return new InvoiceLineId(id);
    }

    private InvoiceLineId(Guid id)
    {
        Value = id;
    }

    public static InvoiceLineId New()
    {
        return new InvoiceLineId();
    }

    public static Result<InvoiceLineId> From(Guid id)
    {
        // rule: not empty
        if (id == Guid.Empty)
        {
            return new Rejected(InvoiceErrors.Id.Empty);
        }

        return new Success<InvoiceLineId>(new InvoiceLineId(id));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
