namespace TheStockKeeper.Domain.Common.Results;

// One typed value from a factory, at the root until named (or made general). The path only feeds Collect; Content,
// Unwrap and Expect ignore it.
public sealed record Success<T> : Placed<Success<T>>
    where T : notnull
{
    public Success(T content)
        : this(Place.Root, content) { }

    private Success(Place place, T content)
        : base(place) => Content = content;

    // R20
    public T Content { get; }

    private protected override Success<T> At(Place place) => new(place, Content);

    public override string ToString() =>
        Place.IsUnplaced ? $"Success {{ {Content} }}" : $"{Place}: {Content}";
}
