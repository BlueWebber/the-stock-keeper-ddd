using System.Collections.Immutable;
using System.Globalization;

namespace TheStockKeeper.Domain.Common.Results;

// Why an issue failed, for a program: a code naming the rule that refused, and the facts that rule states (its
// parameters: "at most 3" carries max = 3). No message: the client owns the wording, in every language (13b). Declared
// once per rule in an XErrors class (MemberErrors.Borrow.LimitReached) and passed whole, so a site can't pair a code
// with the wrong facts.
public sealed record Reason : IComparable<Reason>
{
    // 2^53 - 1, JavaScript's Number.MAX_SAFE_INTEGER: the largest integer every JSON reader holds exactly.
    private const decimal MaxSafeNumber = 9_007_199_254_740_991m;

    // A decimal with at most 15 significant digits survives a double and comes back the same (0.1 isn't exact in binary,
    // but it's read as the closest double and written back as 0.1). More digits are rounded away.
    private const int MaxFractionDigits = 15;

    public string Code { get; }

    // Sorted by name (ordinal), so two reasons with the same facts are equal however they were written. Each value is a
    // string, a bool or a decimal.
    public ImmutableSortedDictionary<string, object> Parameters { get; }

    // R12
    // Only what's wrong in every format is refused: no code, or whitespace in it (a sentence passed as a code). What a
    // code looks like (ours: dotted lowerCamel, loan.limitReached; others: E1042, API_KEY_INVALID) is the app's
    // convention, pinned by its tests. Checked here, so a declared reason (a static readonly field) is checked when its
    // class is first used.
    public Reason(string code, params (string Name, object Value)[] parameters)
    {
        Code = IsToken(code) ? code : throw Misuse.InvalidCode(code);
        ArgumentNullException.ThrowIfNull(parameters);

        var facts = ImmutableSortedDictionary.CreateBuilder<string, object>(StringComparer.Ordinal);
        foreach (var (name, value) in parameters)
        {
            if (!IsToken(name))
            {
                throw Misuse.InvalidParameterName(code, name);
            }

            // JSON's atoms only: a string, a number or a bool. Anything else (a date, a Guid, a value object) is converted
            // where the reason is declared, so its wire spelling is chosen there, on purpose. Every number is held as a
            // decimal, so 3 and 3m are one fact, as they are one JSON number.
            object fact = value switch
            {
                string or bool => value,
                int or long or decimal => Convert.ToDecimal(value, CultureInfo.InvariantCulture),
                _ => throw Misuse.InvalidParameterValue(code, name, value),
            };

            // A JavaScript client (and any reader parsing JSON numbers as doubles) silently gets a different number
            // than was sent when the number doesn't fit a double exactly. Such a number goes as a string, like other
            // APIs send large IDs. Not a matter of taste: wrong in every format, for every such reader.
            if (fact is decimal number && !FitsADouble(number))
            {
                throw Misuse.UnsafeNumber(code, name, number);
            }

            if (!facts.TryAdd(name, fact))
            {
                throw Misuse.DuplicateParameter(code, name);
            }
        }

        Parameters = facts.ToImmutable();
    }

    // R14
    // The generated Equals would compare the dictionary by reference.
    public bool Equals(Reason? other) =>
        other is not null
        && Code == other.Code
        && Parameters.Count == other.Parameters.Count
        && Parameters.All(fact =>
            other.Parameters.TryGetValue(fact.Key, out var value) && fact.Value.Equals(value)
        );

    public override int GetHashCode() =>
        Parameters.Aggregate(Code.GetHashCode(), (hash, fact) =>
            HashCode.Combine(hash, fact.Key, fact.Value)
        );

    // R14
    // Public only through the interface (the sorted set uses it); inside the assembly, called directly, like Place's.
    int IComparable<Reason>.CompareTo(Reason? other) => CompareTo(other);

    // Canonical order: code (ordinal), then parameters, name by name.
    internal int CompareTo(Reason? other)
    {
        ArgumentNullException.ThrowIfNull(other);
        var order = StringComparer.Ordinal.Compare(Code, other.Code);
        if (order is not 0)
        {
            return order;
        }

        foreach (var (mine, theirs) in Parameters.Zip(other.Parameters))
        {
            order = StringComparer.Ordinal.Compare(mine.Key, theirs.Key);
            if (order is 0)
            {
                order = CompareValues(mine.Value, theirs.Value);
            }

            if (order is not 0)
            {
                return order;
            }
        }

        return Parameters.Count.CompareTo(other.Parameters.Count);
    }

    // loan.limitReached { max = 3 }, in invariant spelling (logs are read anywhere).
    public override string ToString() =>
        Parameters.Count is 0
            ? Code
            : $"{Code} {{ {string.Join(", ", Parameters.Select(fact => $"{fact.Key} = {Spelled(fact.Value)}"))} }}";

    private static int CompareValues(object mine, object theirs) =>
        (mine, theirs) switch
        {
            (string a, string b) => StringComparer.Ordinal.Compare(a, b),
            _ when mine.GetType() == theirs.GetType() => ((IComparable)mine).CompareTo(theirs),
            _ => StringComparer.Ordinal.Compare(mine.GetType().Name, theirs.GetType().Name),
        };

    private static string Spelled(object value) =>
        value switch
        {
            string text => $"\"{text}\"",
            bool flag => flag ? "true" : "false",
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "",
        };

    // An integer is exact up to 2^53 - 1 (16 digits); a fraction needs at most 15 significant digits.
    private static bool FitsADouble(decimal number) =>
        decimal.IsInteger(number)
            ? Math.Abs(number) <= MaxSafeNumber
            : SignificantDigits(number) <= MaxFractionDigits;

    // Trailing zeros don't count: dividing by 1.000… strips them (10.50 → 10.5, 2 + 1 = 3 digits; 0.0012 → 2 digits).
    private static int SignificantDigits(decimal number) =>
        (number / 1.0000000000000000000000000000m)
            .ToString(CultureInfo.InvariantCulture)
            .TrimStart('-')
            .Replace(".", "")
            .TrimStart('0')
            .Length;

    // A word a program can match on: something, and no whitespace anywhere.
    private static bool IsToken(string? text) =>
        !string.IsNullOrEmpty(text) && !text.Any(char.IsWhiteSpace);
}
