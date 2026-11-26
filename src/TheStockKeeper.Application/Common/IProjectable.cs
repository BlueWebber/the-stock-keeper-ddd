using System.Linq.Expressions;

namespace TheStockKeeper.Application.Common;

// A read model built from an aggregate by one mapping, used both ways: a query translates it to SQL
// (Infrastructure's ProjectTo), and a command runs it in memory on the aggregate it just saved (Projections.Map).
// One mapping, so a column added to the read model can't appear in one path and not the other.
// It must be translatable by EF: property reads and constructors only, no methods of your own.
public interface IProjectable<TIn, TOut>
    where TOut : IProjectable<TIn, TOut>
{
    static abstract Expression<Func<TIn, TOut>> Projection { get; }
}

// The in-memory side: the projection compiled once per read model (a static field of a generic class has one copy per
// closed type), the first time it's used. Never written by hand, so it can't drift from the projection.
public static class Projections<TIn, TOut>
    where TOut : IProjectable<TIn, TOut>
{
    public static readonly Func<TIn, TOut> Map = TOut.Projection.Compile();
}
