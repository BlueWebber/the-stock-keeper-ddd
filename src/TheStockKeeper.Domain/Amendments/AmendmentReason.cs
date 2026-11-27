using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Amendments;

public sealed record AmendmentReason : IReconstitutable<AmendmentReason, string>
{
    public const int MaxTrimmedLength = 256;
    public string Value { get; }

    private AmendmentReason(string reason)
    {
        Value = reason;
    }

    public static AmendmentReason FromStorage(string reason)
    {
        return new AmendmentReason(reason);
    }

    public static Result<AmendmentReason> Create(string reason)
    {
        // rule: not empty
        if (string.IsNullOrWhiteSpace(reason))
        {
            return new Rejected(AmendmentErrors.Reason.Required);
        }

        var stripped = reason.Trim();

        // rule: max length
        if (stripped.Length > MaxTrimmedLength)
        {
            return new Rejected(AmendmentErrors.Reason.TooLong);
        }

        return new Success<AmendmentReason>(new AmendmentReason(stripped));
    }
}
