namespace TheStockKeeper.Domain.Common.Results;

// A place: a path, or general (about the whole request); validated, canonical, equal by content. Every entry holds
// one. Issues may share a place (several rules on one field, several general issues); values may not. So a result
// keeps the places reserved for its values (its slots) on both branches: a failed typed result keeps where its value
// would have gone, and a failed Collect those of every value it was given, so Collect can refuse two values at one
// place whatever the outcome. Internal.
internal sealed record Place : IComparable<Place>
{
    public static readonly Place Root = new([], isGeneral: false);
    public static readonly Place General = new([], isGeneral: true);

    public IReadOnlyList<string> Path { get; }
    public bool IsGeneral { get; }

    public Place(IReadOnlyList<string> path, bool isGeneral)
    {
        Path = Paths.Canonical(path);
        IsGeneral = isGeneral;

        // R4
        if (isGeneral && Path.Count is not 0)
        {
            throw Misuse.GeneralWithPath(Path);
        }
    }

    // At the root and not general: a forgotten Under.
    public bool IsUnplaced => Path.Count is 0 && !IsGeneral;

    // R5
    // `owner` is what the message names: an entry passes itself; a slot describes itself.
    public Place Under(string name, object? owner = null) =>
        IsGeneral
            ? throw Misuse.GeneralUnderAField(owner ?? $"a value at {this}", name)
            : new([name, .. Path], isGeneral: false);

    // R6
    public Place AsGeneral() => General;

    // R7
    public Place AsGeneralUnlessNamed() => Path.Count is 0 ? AsGeneral() : this;

    // R14
    public int CompareTo(Place? other)
    {
        ArgumentNullException.ThrowIfNull(other);
        var order = Paths.Compare(Path, other.Path);
        return order is not 0 ? order : IsGeneral.CompareTo(other.IsGeneral);
    }

    // The generated Equals would compare the Path list by reference. Every entry's equality rests on this one.
    public bool Equals(Place? other) =>
        other is not null && IsGeneral == other.IsGeneral && Path.SequenceEqual(other.Path);

    public override int GetHashCode() => HashCode.Combine(IsGeneral, Paths.Describe(Path));

    // Where an entry belongs, as text: its path, or "(general)" when it's about the whole request.
    public override string ToString() => IsGeneral ? "(general)" : Paths.Describe(Path);
}
