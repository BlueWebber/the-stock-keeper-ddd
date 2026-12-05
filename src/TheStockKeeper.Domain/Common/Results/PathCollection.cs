using System.Collections.Immutable;

namespace TheStockKeeper.Domain.Common.Results;

// What successes and failures share: an immutable set of entries in canonical order, equal by content and kind. A set:
// identical issues are one (regrouped fields with the same reason make one toast); values never repeat a path (Success
// refuses that before it gets here, since values compare by path and a set would drop the second silently). TSelf is
// the derived type, so Under returns a Rejected from a Rejected. The constructor and Create are private protected: only
// this assembly can add kinds, so the set of kinds stays closed.
public abstract record PathCollection<TSelf, TEntry>
    where TSelf : PathCollection<TSelf, TEntry>
    where TEntry : Placed<TEntry>, IComparable<TEntry>
{
    private protected PathCollection(IEnumerable<TEntry> entries, int parts)
    {
        ArgumentNullException.ThrowIfNull(entries);
        // R14
        Entries = ImmutableSortedSet.CreateRange(entries);
        Parts = parts;
    }

    internal IReadOnlyList<TEntry> Entries { get; }

    // R1, R6
    // How many results went into this one: 1 for a single rule or value, the sum for Collect. Kept whatever the
    // outcome (a passing check leaves no entry, but it still counts), so AsGeneral refuses a collected result on both
    // branches. How it was built, not what it says: equality ignores it.
    internal int Parts { get; }

    // R5
    // One level down: `name` goes in front of every entry's path. Throws if any entry is general.
    public TSelf Under(string name) => Create(Entries.Select(entry => entry.Under(name)), Parts);

    // R6
    // Everything is about the whole request, whatever path it had: the use case regroups (a rule the Domain named by
    // parameter can still be a toast on this page). The use case's decision, never the Domain's: an aggregate doesn't
    // know whether its rule is a toast (a page with no field for it) or a field error (a form that has one). It
    // regroups one result: a collected one would merge several fields (or values) into the one general slot, so it
    // throws, whatever the outcome; make each part general before collecting it.
    public TSelf AsGeneral() =>
        Parts > 1
            ? throw Misuse.RegroupingCollected(Parts)
            : Create(Entries.Select(entry => entry.AsGeneral()), Parts);

    // R7
    // Only what nobody named is general; named entries stay. For a result that is either about the whole request or
    // about a field the Domain named (a rule that names the parameter it refuses). Never merges named places, so a
    // collected result may use it.
    public TSelf AsGeneralUnlessNamed() =>
        Create(Entries.Select(entry => entry.AsGeneralUnlessNamed()), Parts);

    private protected abstract TSelf Create(IEnumerable<TEntry> entries, int parts);

    // R14
    // EqualityContract: a Rejected never equals a NotFound with the same issues. (The generated Equals would compare
    // the list by reference.)
    public virtual bool Equals(PathCollection<TSelf, TEntry>? other) =>
        other is not null
        && EqualityContract == other.EqualityContract
        && Entries.SequenceEqual(other.Entries);

    public override int GetHashCode() => Entries.Aggregate(0, HashCode.Combine);
}
