using TheStockKeeper.Application.Common;

namespace TheStockKeeper.Infrastructure.Persistence.Queries;

internal static class QueryableExtensions
{
    // The one way a query builds a read model: by its registered projection, translated to SQL. Select itself is banned
    // in this project (BannedSymbols.txt), so a hand-written mapping, or an in-memory Select after ToListAsync, can't
    // creep in.
    public static IQueryable<TOut> ProjectTo<TIn, TOut>(this IQueryable<TIn> query)
        where TOut : IProjectable<TIn, TOut>
    {
#pragma warning disable RS0030 // the one allowed Select: always with a registered projection
        return query.Select(TOut.Projection);
#pragma warning restore RS0030
    }
}
