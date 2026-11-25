namespace TheStockKeeper.Domain.Common.Results;

// A path through the input: ["Address", "Street"] is address.street on the wire; [] is the root. Segments are
// validated and start uppercase, so a parameter (amount) and a property (Amount) are the same path and plain ordinal
// comparison works; it mirrors the wire's camelCase (except a leading acronym: IPAddress and IpAddress both become
// ipAddress). Segments never contain '.', so a dot-joined path is unambiguous.
internal static class Paths
{
    public static IReadOnlyList<string> Canonical(IReadOnlyList<string> path)
    {
        ArgumentNullException.ThrowIfNull(path);

        List<string> canonical = [];
        foreach (var segment in path)
        {
            // R3
            // Blank: a key that says nothing. Dotted: a nesting written as one name.
            if (string.IsNullOrWhiteSpace(segment))
            {
                throw Misuse.BlankSegment(canonical.Count, path);
            }

            if (segment.Contains('.'))
            {
                throw Misuse.DottedSegment(canonical.Count, path);
            }

            canonical.Add(char.ToUpperInvariant(segment[0]) + segment[1..]);
        }

        return canonical.AsReadOnly();
    }

    // Segment by segment, ordinal; a path comes before the longer paths it starts (root, Address, Address.Street,
    // Email).
    public static int Compare(IReadOnlyList<string> x, IReadOnlyList<string> y)
    {
        for (var i = 0; i < Math.Min(x.Count, y.Count); i++)
        {
            var bySegment = StringComparer.Ordinal.Compare(x[i], y[i]);
            if (bySegment is not 0)
            {
                return bySegment;
            }
        }

        return x.Count.CompareTo(y.Count);
    }

    public static bool StartsWith(IReadOnlyList<string> path, IReadOnlyList<string> prefix) =>
        path.Count >= prefix.Count && path.Take(prefix.Count).SequenceEqual(prefix);

    public static bool EndsWith(IReadOnlyList<string> path, IReadOnlyList<string> ending) =>
        path.Count >= ending.Count && path.Skip(path.Count - ending.Count).SequenceEqual(ending);

    public static string Describe(IReadOnlyList<string> path) =>
        path.Count is 0 ? "(root)" : string.Join('.', path);

    // A path's ending, in whole segments: a full path is its own ending; no ending = the root.
    public static bool HasEnding(IReadOnlyList<string> path, IReadOnlyList<string> ending) =>
        ending.Count is 0 ? path.Count is 0 : EndsWith(path, ending);
}
