namespace TheStockKeeper.Domain.Common.Results;

// One parsed value and where it was collected. Values need value equality (value objects have it; an entity compares by
// identity).
public sealed record NamedValue : Placed<NamedValue>, IComparable<NamedValue>
{
    public object Value { get; }

    internal NamedValue(Place place, object value)
        : base(place)
    {
        ArgumentNullException.ThrowIfNull(value);
        Value = value;
    }

    private protected override NamedValue At(Place place) => new(place, Value);

    // R14
    // Places are unique within a Success, so the place alone orders values.
    int IComparable<NamedValue>.CompareTo(NamedValue? other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Place.CompareTo(other.Place);
    }

    public override string ToString() => $"{Place}: {Value}";
}
