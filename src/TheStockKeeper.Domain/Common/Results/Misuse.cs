using System.Globalization;

namespace TheStockKeeper.Domain.Common.Results;

// Every exception the results framework throws (but the ThrowIfNull guards), one method per misuse. Each one means a
// caller bug (the API was asked for something it refuses), never a rejection a client should see. ArgumentException
// for a bad argument, InvalidOperationException for an operation the result's state doesn't allow. The names are meant
// to double as analyzer diagnostic names.
// Methods, never stored instances: throwing writes the stack trace into the exception object.
internal static class Misuse
{
    // Paths

    // R3
    public static ArgumentException BlankSegment(int index, IReadOnlyList<string> path) =>
        BadSegment(index, "blank", path);

    // R3
    // A nesting written as one name: nest with Under instead.
    public static ArgumentException DottedSegment(int index, IReadOnlyList<string> path) =>
        BadSegment(index, "dotted", path);

    // R15
    public static InvalidOperationException AmbiguousEnding(
        IReadOnlyList<string> ending,
        IEnumerable<IReadOnlyList<string>> matches
    ) =>
        new(
            $"{Paths.Describe(ending)} is ambiguous: {string.Join(", ", matches.Select(Paths.Describe))} all end with "
                + "it; name more of the path"
        );

    // Placement

    // R4
    // Something named after a field is about that field: the flag never sits with a path.
    public static ArgumentException GeneralWithPath(IReadOnlyList<string> path) =>
        new(
            $"Something general has no path, but this is under {Paths.Describe(path)}",
            "isGeneral"
        );

    // R5
    // The whole request isn't part of one of its fields.
    public static InvalidOperationException GeneralUnderAField(object what, string name) =>
        new($"\"{what}\" is about the whole request, so it can't go under {name}");

    // R6
    public static InvalidOperationException RegroupingCollected(int parts) =>
        new(
            $"This result collects {parts} results, and the general slot holds one: make each one general before "
                + "collecting it, or use AsGeneralUnlessNamed"
        );

    // R8
    public static ArgumentException Unplaced(object what) =>
        new(
            $"Name every result with Under (or make it AsGeneral) before collecting it: {what}",
            "results"
        );

    // R9
    public static ArgumentException DuplicatePlace(Place place) =>
        new(
            $"Two results would put a value at {place}, whether or not they succeed: give each its own Under",
            "results"
        );

    // Content

    // R12
    // A code is the contract the client matches on: a sentence, a blank or a typo'd shape is a bug.
    public static ArgumentException InvalidCode(string? code) =>
        new(
            $"\"{code}\" isn't a code: a code is one word with no whitespace (\"loan.limitReached\")",
            "code"
        );

    // R12
    public static ArgumentException InvalidParameterName(string code, string? name) =>
        new(
            $"{code}: \"{name}\" isn't a parameter name: a name is one word with no whitespace (\"max\")",
            "parameters"
        );

    // R12
    // JSON's atoms only; anything else is converted where the reason is declared (Money goes as its Amount, a date as
    // the string the rule wants).
    public static ArgumentException InvalidParameterValue(
        string code,
        string name,
        object? value
    ) =>
        new(
            $"{code}: {name} is a {value?.GetType().Name ?? "null"}; a parameter is a string, a number (int, long, "
                + "decimal) or a bool: convert anything else to one where the reason is declared",
            "parameters"
        );

    // R12
    // A number a double can't hold exactly: a client reading JSON numbers as doubles (every browser) gets another
    // number, silently.
    public static ArgumentException UnsafeNumber(string code, string name, decimal number) =>
        new(
            $"{code}: {name} = {number.ToString(CultureInfo.InvariantCulture)} doesn't fit a double exactly (integers "
                + "within ±(2^53 - 1), fractions with at most 15 significant digits), so JavaScript and other readers "
                + "that parse JSON numbers as doubles would read another number: send it as a string",
            "parameters"
        );

    // R12
    public static ArgumentException DuplicateParameter(string code, string name) =>
        new($"{code}: {name} is given twice", "parameters");

    // R13
    // A failure that gives no reason would reach the client saying nothing.
    public static ArgumentException NoIssue() =>
        new("A failure needs at least one issue", "issues");

    // R9
    public static ArgumentException DuplicateValue(string path) =>
        new($"Two values were collected under {path}", "values");

    // Collecting

    // R11
    public static ArgumentException NotAResult(object? result) =>
        new(
            result is null
                ? "Collect needs results, not null"
                : $"Collect doesn't know a {result.GetType().Name}",
            "results"
        );

    // R10
    public static ArgumentException MixedFailureKinds(Failure first, Failure other) =>
        new(
            $"Collect combines failures of one kind, but got a {first.Value.GetType().Name} and a "
                + $"{other.Value.GetType().Name}: return the route's NotFound before collecting",
            "results"
        );

    // Reading

    // R15
    public static InvalidOperationException NothingCollectedUnder(
        IReadOnlyList<string> ending,
        IReadOnlyList<NamedValue> collected
    ) =>
        new(
            $"Nothing was collected under {Paths.Describe(ending)}; collected: "
                + (
                    collected.Count is 0
                        ? "nothing"
                        : string.Join(", ", collected.Select(value => Paths.Describe(value.Path)))
                )
        );

    // R15
    public static InvalidOperationException WrongType(NamedValue value, Type expected) =>
        new(
            $"{Paths.Describe(value.Path)} holds a {value.Value.GetType().Name}, not a {expected.Name}"
        );

    // R17
    // Misused on a success, it throws on the common path, so the first valid request shows it.
    public static InvalidOperationException NotAFailure() =>
        new("This result is a success: check `is not Success` first");

    // R18
    // An escape hatch (Expect, Unwrap) whose trust was misplaced: "a stored email should be valid, but it was
    // rejected".
    public static InvalidOperationException ExpectationFailed(string reason, Failure failure) =>
        new(
            failure switch
            {
                Rejected rejected => $"{reason}, but it was rejected:\n{rejected}",
                NotFound notFound => $"{reason}, but it wasn't found: {Messages(notFound.Issues)}",
                Conflict conflict => $"{reason}, but it conflicted: {Messages(conflict.Issues)}",
                Unavailable unavailable =>
                    $"{reason}, but something it needed was unavailable: {Messages(unavailable.Issues)}",
            }
        );

    private static ArgumentException BadSegment(int index, string what, IReadOnlyList<string> path)
    {
        // Quoted, so a blank segment stays visible ([""] would print like the root, []).
        var quoted = string.Join(", ", path.Select(each => $"\"{each}\""));
        return new($"Path segment {index} is {what} in [{quoted}]", "path");
    }

    private static string Messages(IReadOnlyList<Issue> issues) => string.Join("; ", issues);
}
