namespace TheStockKeeper.Domain.Common.Results;

// R1
// What Collect reads from any result (Result or Result<T>) without knowing its T. All but Values whatever the outcome:
// its slots (where its values are, or would have been), how its checks were placed, how many results went into it.
internal interface IHasPlaces
{
    // The places this result reserves for values, whatever the outcome: filled on success (Values), empty on failure.
    // Issues have their own places.
    IReadOnlyList<Place> Slots { get; }
    CheckPlacement Checks { get; }
    int Parts { get; }
    IEnumerable<NamedValue> Values { get; }
}
