namespace TheStockKeeper.Domain.Common.Results;

// Every failure kind: at least one issue (a failure that gives no reason would reach the client saying nothing).
public abstract record FailureCollection<TSelf> : PathCollection<TSelf, Issue>
    where TSelf : FailureCollection<TSelf>
{
    private protected FailureCollection(IEnumerable<Issue> issues, int parts)
        : base(issues, parts)
    {
        // R13
        // A guard, unreachable today (see AtTheRoot): a failure with no reason would reach the client saying nothing.
        if (Entries.Count is 0)
        {
            throw Misuse.NoIssue();
        }
    }

    public IReadOnlyList<Issue> Issues => Entries;

    // R16
    // The subtree of failures under one field, read from the root like a file path: every issue whose path starts with
    // `path`, re-rooted (x.Under(n).GetTree(n) == x; GetTree("Address") includes Address.Street). No path = the whole
    // failure. Null when nothing failed under it. From the root on purpose, unlike GetResult's lookup by ending: a
    // failure holds only the fields that failed, so an ending shared by two of them would be ambiguous (and throw) only
    // when both fail, a throw that depends on the outcome.
    public TSelf? GetTree(params string[] path)
    {
        var field = Paths.Canonical(path);
        List<Issue> under = [.. Issues.Where(issue => Paths.StartsWith(issue.Path, field))];
        return under.Count is 0
            ? null
            : Create(under.Select(issue => issue.WithoutPrefix(field.Count)), Parts);
    }

    // One issue per line ("\n", not Environment.NewLine: logs are read by services on an OS we can't assume).
    public sealed override string ToString() => string.Join('\n', Issues);

    // R13
    // A required first reason: a failure made outside the framework has at least one issue, and every operation here
    // builds from one that has (a move maps issue to issue, GetTree returns null for none, Collect needs a failure).
    private protected static IEnumerable<Issue> AtTheRoot(Reason reason, Reason[] moreReasons)
    {
        ArgumentNullException.ThrowIfNull(moreReasons);
        return [new Issue([], reason), .. moreReasons.Select(each => new Issue([], each))];
    }
}
