namespace TheStockKeeper.Domain.Common.Results;

// An optional input after parsing: a value when it was sent, none when it wasn't (only null counts as not sent).
// Made by Result.Optional and read with GetResult<Optional<T>>(name), like any other value.
//
// Why a value and not "nothing collected": the success that holds it reserves the field's slot on every run, sent or
// not, so a misspelled name or the wrong type still throws on the first run (R1, R9), and Collect places it like any
// value (R8). A struct, so an Optional itself is never null.
public readonly record struct Optional<T>
    where T : class
{
    private Optional(T value) => Value = value;

    // Only Result.Optional builds one, from a successful parse, so a "value" is never null.
    internal static Optional<T> Some(T value) => new(value);

    // The default: not sent.
    internal static Optional<T> None => default;

    // The parsed value, or null when it wasn't sent.
    public T? Value { get; }

    public bool HasValue => Value is not null;

    // Read as the nullable it stands for, wherever one is expected: `PersonEmail? email = success.GetResult<…>(…)`, or
    // passed straight to a `PersonEmail?` parameter. (With `var`, the variable stays an Optional.)
    public static implicit operator T?(Optional<T> optional) => optional.Value;

    public override string ToString() => Value?.ToString() ?? "None";
}
