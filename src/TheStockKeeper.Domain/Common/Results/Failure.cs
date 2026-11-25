using System.Runtime.CompilerServices;

namespace TheStockKeeper.Domain.Common.Results;

// Class-based unions ([Union] records): never an empty default, only a null, which nullable analysis refuses. Patterns
// don't see through nesting: write `result.GetFailure() is Rejected rejected`, not `result is Rejected`.

// Why something failed: exactly one kind, holding every failure of that kind.
[Union]
public sealed record Failure : IUnion
{
    public Failure(Rejected value) => Value = value;

    public Failure(NotFound value) => Value = value;

    public Failure(Conflict value) => Value = value;

    public Failure(Unavailable value) => Value = value;

    public object Value { get; }

    public Failure Under(string name) =>
        this switch
        {
            Rejected rejected => rejected.Under(name),
            NotFound notFound => notFound.Under(name),
            Conflict conflict => conflict.Under(name),
            Unavailable unavailable => unavailable.Under(name),
        };

    public Failure AsGeneral() =>
        this switch
        {
            Rejected rejected => rejected.AsGeneral(),
            NotFound notFound => notFound.AsGeneral(),
            Conflict conflict => conflict.AsGeneral(),
            Unavailable unavailable => unavailable.AsGeneral(),
        };

    public Failure AsGeneralUnlessNamed() =>
        this switch
        {
            Rejected rejected => rejected.AsGeneralUnlessNamed(),
            NotFound notFound => notFound.AsGeneralUnlessNamed(),
            Conflict conflict => conflict.AsGeneralUnlessNamed(),
            Unavailable unavailable => unavailable.AsGeneralUnlessNamed(),
        };

    public IReadOnlyList<Issue> Issues =>
        this switch
        {
            Rejected rejected => rejected.Issues,
            NotFound notFound => notFound.Issues,
            Conflict conflict => conflict.Issues,
            Unavailable unavailable => unavailable.Issues,
        };

    internal int Parts =>
        this switch
        {
            Rejected rejected => rejected.Parts,
            NotFound notFound => notFound.Parts,
            Conflict conflict => conflict.Parts,
            Unavailable unavailable => unavailable.Parts,
        };

    // The same failure counted as one result: a typed result is one value, however its factory built its failure.
    internal Failure AsOnePart() =>
        this switch
        {
            Rejected rejected => new Rejected(rejected.Issues, parts: 1),
            NotFound notFound => new NotFound(notFound.Issues, parts: 1),
            Conflict conflict => new Conflict(conflict.Issues, parts: 1),
            Unavailable unavailable => new Unavailable(unavailable.Issues, parts: 1),
        };

    public override string ToString() => Value.ToString() ?? "";
}
