using System.Runtime.CompilerServices;

namespace TheStockKeeper.Domain.Common.Results;

[Union]
public sealed record Result<T> : IUnion, IHasPlaces
    where T : notnull
{
    public Result(Success<T> value) => Value = value;

    // A failed parse: its value would have sat at the root, until named. One value is one result, even if its factory
    // collected its own parts (an Address from Street and City).
    public Result(Failure value) => Value = value.AsOnePart();

    private Result(Failure value, Place slot)
    {
        Value = value;
        failedSlot = slot;
    }

    public object Value { get; }

    // R1, R9
    private readonly Place failedSlot = Place.Root;

    // Where the value is, or would have been: one slot, whatever the outcome.
    IReadOnlyList<Place> IHasPlaces.Slots =>
        [Value is Success<T> success ? success.Place : failedSlot];

    // A typed result is one value, not a check.
    CheckPlacement IHasPlaces.Checks => CheckPlacement.None;

    int IHasPlaces.Parts => 1;

    IEnumerable<NamedValue> IHasPlaces.Values =>
        Value is Success<T> success ? [new NamedValue(success.Place, success.Content)] : [];

    public static implicit operator Result<T>(Rejected value) => new(new Failure(value));

    public static implicit operator Result<T>(NotFound value) => new(new Failure(value));

    public static implicit operator Result<T>(Conflict value) => new(new Failure(value));

    public static implicit operator Result<T>(Unavailable value) => new(new Failure(value));

    public Result<T> Under(string name) =>
        this switch
        {
            Success<T> success => success.Under(name),
            Failure failure => new Result<T>(failure.Under(name), failedSlot.Under(name)),
        };

    // R6
    // The failure becomes a toast; the value becomes the general value (read with GetResult<T>(), no path).
    public Result<T> AsGeneral() =>
        this switch
        {
            Success<T> success => success.AsGeneral(),
            Failure failure => new Result<T>(failure.AsGeneral(), failedSlot.AsGeneral()),
        };

    // R7
    public Result<T> AsGeneralUnlessNamed() =>
        this switch
        {
            Success<T> success => success.AsGeneralUnlessNamed(),
            Failure failure => new Result<T>(
                failure.AsGeneralUnlessNamed(),
                failedSlot.AsGeneralUnlessNamed()
            ),
        };

    // R17
    public Failure GetFailure() => Value as Failure ?? throw Misuse.NotAFailure();

    // R18
    // Escape hatch for a caller that has just checked it can't fail (Rust's unwrap). Prefer Expect: it says why.
    public T Unwrap() => Expect($"Expected a valid {typeof(T).Name}");

    // R18
    // Escape hatch for a caller that trusts where the value came from (the database, configuration, a constant), with
    // the reason phrased "… should …" (Rust's expect): "a stored email should be valid, but it was rejected: …".
    public T Expect(string reason) =>
        this switch
        {
            Success<T> success => success.Content,
            Failure failure => throw Misuse.ExpectationFailed(reason, failure),
        };
}
