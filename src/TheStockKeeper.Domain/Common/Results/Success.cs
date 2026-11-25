namespace TheStockKeeper.Domain.Common.Results;

// Values collected under their paths; empty = "it succeeded, nothing to return". Paths are unique (several issues at
// one path is normal; several values is a bug: that's where the mirror with failures stops).
public sealed record Success : PathCollection<Success, NamedValue>
{
    public Success()
        : base([], parts: 1) { }

    internal Success(IEnumerable<NamedValue> values, int parts)
        : base(Unique(values), parts) { }

    // R9
    // A guard, unreachable today: Collect refused two values at one place, and moves keep places apart (Under prepends
    // to every path, AsGeneral takes at most one value, AsGeneralUnlessNamed leaves placed values alone). Kept because
    // the set would keep the first value at a path and drop the second without a word.
    private static List<NamedValue> Unique(IEnumerable<NamedValue> values)
    {
        List<NamedValue> listed = [.. values];
        var duplicate = listed
            .GroupBy(value => Paths.Describe(value.Path))
            .FirstOrDefault(alike => alike.Count() > 1);
        return duplicate is null ? listed : throw Misuse.DuplicateValue(duplicate.Key);
    }

    // R15
    // The one value whose path ends with `ending` (whole segments: "Rate" never matches DailyRate), so a caller's Under
    // calls can all sit at its Collect; a full path is its own ending. No ending = the general value. Nothing, several
    // (ambiguous) or another type: a bug in the caller, so it throws on the first valid run. Safe to look up by ending
    // because a Success holds every value that was collected, so an ending is ambiguous on every run or on none.
    public T GetResult<T>(params string[] ending)
        where T : notnull
    {
        var canonical = Paths.Canonical(ending);
        // Paths are unique in a Success (R9), so each match is a different path.
        List<NamedValue> matches =
        [
            .. Entries.Where(value => Paths.HasEnding(value.Path, canonical)),
        ];
        var named = matches.Count switch
        {
            0 => throw Misuse.NothingCollectedUnder(canonical, Entries),
            1 => matches[0],
            _ => throw Misuse.AmbiguousEnding(canonical, matches.Select(value => value.Path)),
        };

        return named.Value is T value ? value : throw Misuse.WrongType(named, typeof(T));
    }

    private protected override Success Create(IEnumerable<NamedValue> values, int parts) =>
        new(values, parts);

    public override string ToString() =>
        Entries.Count is 0 ? "Success" : string.Join('\n', Entries);
}
