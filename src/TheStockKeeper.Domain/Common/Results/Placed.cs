namespace TheStockKeeper.Domain.Common.Results;

// Something with a place: named with Under (one level down), or general: about the whole request (at the root on
// purpose). An entry at the root that is neither is waiting for a name. The moves are written here once; each entry
// only says how to rebuild itself at another place (At). The constructor is private protected: only this assembly
// adds entry kinds. Moves are internal: callers place results, never single entries.
public abstract record Placed<TSelf>
    where TSelf : Placed<TSelf>
{
    private protected Placed(Place place) => Place = place;

    internal Place Place { get; }
    public IReadOnlyList<string> Path => Place.Path;
    public bool IsGeneral => Place.IsGeneral;

    // One level down. Throws on a general entry (R5, in Place.Under, which names this entry).
    internal TSelf Under(string name) => At(Place.Under(name, this));

    // Regrouped into the general slot: any path is dropped.
    internal TSelf AsGeneral() => At(Place.AsGeneral());

    internal TSelf AsGeneralUnlessNamed() => At(Place.AsGeneralUnlessNamed());

    // The same entry at another place.
    private protected abstract TSelf At(Place place);
}
