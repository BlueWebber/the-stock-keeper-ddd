namespace TheStockKeeper.Domain.Amendments;

public static class AmendmentErrors
{
    public static class Id
    {
        public static readonly Common.Results.Reason Empty = new("id.empty");
    }

    public static class Reason
    {
        public static readonly Common.Results.Reason Required = new("reason.required");
        public static readonly Common.Results.Reason TooLong = new(
            "reason.tooLong",
            ("max", AmendmentReason.MaxTrimmedLength)
        );
    }
}
