using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace TheStockKeeper.Domain.Common.Results;

[Union]
public sealed record Result : IUnion, IHasPlaces
{
    // R8
    // A valueless success is a check that passed, not placed yet; one holding values came from Collect (its values
    // carry their own places).
    public Result(Success value)
    {
        Value = value;
        checks = value.Entries.Count is 0 ? CheckPlacement.Unplaced : CheckPlacement.None;
    }

    // R8
    // A failure made outside Collect never held values: a rule's check, or a handler returning GetFailure(). It's
    // placed as its issues are (`new Rejected("…").Under("Email")` converts already named).
    public Result(Failure value)
    {
        Value = value;
        checks =
            value.Issues.Any(issue => issue.Place.IsUnplaced) ? CheckPlacement.Unplaced
            : value.Issues.Any(issue => issue.IsGeneral) ? CheckPlacement.General
            : CheckPlacement.Named;
    }

    // Collect, and moves of a result already built: the placement travels with it.
    private Result(object value, CheckPlacement checks, IEnumerable<Place> failedSlots)
    {
        Value = value;
        this.checks = checks;
        // Sorted, so equality doesn't depend on Collect's argument order; a set, since Collect refused duplicates.
        this.failedSlots = ImmutableSortedSet.CreateRange(failedSlots);
    }

    public object Value { get; }

    private readonly CheckPlacement checks;

    // R1, R9
    // A failed Collect: the slots of the values it was given (where they would have gone).
    private readonly ImmutableSortedSet<Place> failedSlots = [];

    IReadOnlyList<Place> IHasPlaces.Slots =>
        Value is Success success ? [.. success.Entries.Select(value => value.Place)] : failedSlots;

    CheckPlacement IHasPlaces.Checks => checks;

    int IHasPlaces.Parts =>
        this switch
        {
            Success success => success.Parts,
            Failure failure => failure.Parts,
        };

    IEnumerable<NamedValue> IHasPlaces.Values => Value is Success success ? success.Entries : [];

    // So `return new Rejected(...)` works like returning a case.
    public static implicit operator Result(Rejected value) => new(new Failure(value));

    public static implicit operator Result(NotFound value) => new(new Failure(value));

    public static implicit operator Result(Conflict value) => new(new Failure(value));

    public static implicit operator Result(Unavailable value) => new(new Failure(value));

    public Result Under(string name) =>
        new(
            this switch
            {
                Success success => success.Under(name),
                Failure failure => failure.Under(name),
            },
            checks switch
            {
                // R5
                CheckPlacement.General => throw Misuse.GeneralUnderAField(
                    "a check about the whole request",
                    name
                ),
                CheckPlacement.None => CheckPlacement.None,
                _ => CheckPlacement.Named,
            },
            failedSlots.Select(slot => slot.Under(name))
        );

    // R6
    // One result only: a collected one throws, passed or failed (both branches know how many results went in).
    public Result AsGeneral() =>
        new(
            this switch
            {
                Success success => success.AsGeneral(),
                Failure failure => failure.AsGeneral(),
            },
            checks is CheckPlacement.None ? CheckPlacement.None : CheckPlacement.General,
            failedSlots.Select(slot => slot.AsGeneral())
        );

    // R7
    public Result AsGeneralUnlessNamed() =>
        new(
            this switch
            {
                Success success => success.AsGeneralUnlessNamed(),
                Failure failure => failure.AsGeneralUnlessNamed(),
            },
            checks is CheckPlacement.Unplaced ? CheckPlacement.General : checks,
            failedSlots.Select(slot => slot.AsGeneralUnlessNamed())
        );

    // R17
    // For the failure branch, after `is not Success`: a Failure converts to any Result or Result<T>.
    public Failure GetFailure() => Value as Failure ?? throw Misuse.NotAFailure();

    // Every failure side by side, or one Success holding every value under its path. Checked first, whatever the
    // outcome: every value's slot (a failed result's too: where its value would have gone) is named or general, and no
    // two are alike, so the Success could always read each one back; every check is named or general (a forgotten
    // Under), passed or not, which places their issues too. Failures must be one kind: correct code only collects
    // Rejected (the route's NotFound returns first, Conflict comes from the save, Unavailable from an awaited call that
    // returns early), so a mix is a handler bug and
    // throws. It returns a Result, so it can be collected again; it keeps its places (a failed one, its slots
    // too).
    public static Result Collect(params IUnion[] results)
    {
        ArgumentNullException.ThrowIfNull(results);

        List<Place> slots = [];
        List<CheckPlacement> checks = [];
        var parts = 0;
        List<NamedValue> values = [];
        List<Failure> failures = [];
        foreach (var result in results)
        {
            // R11
            if (result is not IHasPlaces placed)
            {
                throw Misuse.NotAResult(result);
            }

            // R8
            slots.AddRange(
                placed.Slots.Select(slot =>
                    slot.IsUnplaced ? throw Misuse.Unplaced($"a value at {slot}") : slot
                )
            );
            checks.Add(
                placed.Checks is CheckPlacement.Unplaced
                    ? throw Misuse.Unplaced(
                        result.Value is Failure unplaced ? unplaced : "a check that passed"
                    )
                    : placed.Checks
            );
            parts += placed.Parts;
            values.AddRange(placed.Values);

            if (result.Value is Failure failure)
            {
                // R10
                if (
                    failures.Count is not 0
                    && failures[0].Value.GetType() != failure.Value.GetType()
                )
                {
                    throw Misuse.MixedFailureKinds(failures[0], failure);
                }

                failures.Add(failure);
            }
        }

        // R9
        if (slots.GroupBy(slot => slot).FirstOrDefault(alike => alike.Count() > 1) is { } duplicate)
        {
            throw Misuse.DuplicatePlace(duplicate.Key);
        }

        var collectedChecks =
            checks.Contains(CheckPlacement.General) ? CheckPlacement.General
            : checks.Contains(CheckPlacement.Named) ? CheckPlacement.Named
            : CheckPlacement.None;

        if (failures.Count is 0)
        {
            return new Result(new Success(values, parts), collectedChecks, []);
        }

        // Every issue is placed already: an input whose issues weren't would have been unplaced itself (moves place
        // both together), and was refused above, whatever its outcome.
        var issues = failures.SelectMany(failure => failure.Issues);
        Failure collected = failures[0] switch
        {
            Rejected => new Rejected(issues, parts),
            NotFound => new NotFound(issues, parts),
            Conflict => new Conflict(issues, parts),
            Unavailable => new Unavailable(issues, parts),
        };
        return new Result(collected, collectedChecks, slots);
    }

    // A thing that must exist: missing is a Rejected (a 422 field error once named), found is a typed success, so it
    // comes out of the checked result without `!`.
    public static Result<T> MustExist<T>(T? value, Reason reason)
        where T : class => value is null ? new Rejected(reason) : new Success<T>(value);

    // An optional input: null (not sent) is a success holding no value; anything else goes through `parse`, its value
    // wrapped and its failure kept. Either way the result is one value, so the field reserves its slot on every run
    // (R1, R9): read it with GetResult<Optional<T>>(name). Place it with Under like any value (R2), and pass the raw,
    // unplaced parse (a factory such as PersonEmail.Create), so its places start at the root.
    //   Result.Optional(command.Email, PersonEmail.Create).Under(nameof(command.Email))
    public static Result<Optional<T>> Optional<TIn, T>(TIn? input, Func<TIn, Result<T>> parse)
        where TIn : class
        where T : class => Optional(input is not null, () => parse(input!));

    // The same for anything else: several inputs, or value types (decimal?). The caller says what "sent" means, and
    // `parse` runs only when it's true, so it may dereference the inputs it was given.
    //   Result.Optional(command.Amount is not null, () => Money.Create(command.Amount!.Value, command.Currency!))
    public static Result<Optional<T>> Optional<T>(bool sent, Func<Result<T>> parse)
        where T : class =>
        !sent
            ? new Success<Optional<T>>(Results.Optional<T>.None)
            : parse() switch
            {
                Success<T> success => new Success<Optional<T>>(
                    Results.Optional<T>.Some(success.Content)
                ),
                Failure failure => new Result<Optional<T>>(failure),
            };

    // The generated Equals would compare the list by reference. A success's slots come from its entries, which
    // Value already compares.
    public bool Equals(Result? other) =>
        other is not null
        && Value.Equals(other.Value)
        && checks == other.checks
        && failedSlots.SequenceEqual(other.failedSlots);

    public override int GetHashCode() => HashCode.Combine(Value, checks, failedSlots.Count);
}
