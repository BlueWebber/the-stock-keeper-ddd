namespace TheStockKeeper.Domain.Common.Results;

// One failed rule, and where it belongs. Several failures on one field are several issues with the same path. Every
// issue goes through a constructor (no `with`), so it's valid and canonical.
public sealed record Issue : Placed<Issue>, IComparable<Issue>
{
    public Reason Reason { get; }

    // The reason is checked before the path.
    public Issue(IReadOnlyList<string> path, Reason reason, bool isGeneral = false)
        : this(Required(reason), new Place(path, isGeneral)) { }

    private Issue(Reason reason, Place place)
        : base(place) => Reason = reason;

    private protected override Issue At(Place place) => new(Reason, place);

    // As seen from inside one of its path's prefixes (GetTree): the prefix's segments are dropped.
    internal Issue WithoutPrefix(int segments) => new([.. Path.Skip(segments)], Reason, IsGeneral);

    // R14
    // Canonical order: place (path, then flag), then reason (code, then parameters).
    int IComparable<Issue>.CompareTo(Issue? other)
    {
        ArgumentNullException.ThrowIfNull(other);
        var order = Place.CompareTo(other.Place);
        return order is not 0 ? order : Reason.CompareTo(other.Reason);
    }

    public override string ToString() => $"{Place}: {Reason}";

    private static Reason Required(Reason reason)
    {
        ArgumentNullException.ThrowIfNull(reason);
        return reason;
    }
}
