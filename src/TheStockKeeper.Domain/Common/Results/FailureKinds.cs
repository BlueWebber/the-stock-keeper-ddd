namespace TheStockKeeper.Domain.Common.Results;

// A rule refused the request: 422.
public sealed record Rejected : FailureCollection<Rejected>
{
    public Rejected(Reason reason, params Reason[] moreReasons)
        : base(AtTheRoot(reason, moreReasons), parts: 1) { }

    internal Rejected(IEnumerable<Issue> issues, int parts)
        : base(issues, parts) { }

    private protected override Rejected Create(IEnumerable<Issue> issues, int parts) =>
        new(issues, parts);
}

// Something looked up doesn't exist: 404.
public sealed record NotFound : FailureCollection<NotFound>
{
    public NotFound(Reason reason, params Reason[] moreReasons)
        : base(AtTheRoot(reason, moreReasons), parts: 1) { }

    internal NotFound(IEnumerable<Issue> issues, int parts)
        : base(issues, parts) { }

    private protected override NotFound Create(IEnumerable<Issue> issues, int parts) =>
        new(issues, parts);
}

// Someone else saved first: 409, reload and try again.
public sealed record Conflict : FailureCollection<Conflict>
{
    public Conflict(Reason reason, params Reason[] moreReasons)
        : base(AtTheRoot(reason, moreReasons), parts: 1) { }

    internal Conflict(IEnumerable<Issue> issues, int parts)
        : base(issues, parts) { }

    private protected override Conflict Create(IEnumerable<Issue> issues, int parts) =>
        new(issues, parts);
}

// Something needed is down right now: 503, try again later. Placed like any kind: the use case decides where (R2).
public sealed record Unavailable : FailureCollection<Unavailable>
{
    public Unavailable(Reason reason, params Reason[] moreReasons)
        : base(AtTheRoot(reason, moreReasons), parts: 1) { }

    internal Unavailable(IEnumerable<Issue> issues, int parts)
        : base(issues, parts) { }

    private protected override Unavailable Create(IEnumerable<Issue> issues, int parts) =>
        new(issues, parts);
}
