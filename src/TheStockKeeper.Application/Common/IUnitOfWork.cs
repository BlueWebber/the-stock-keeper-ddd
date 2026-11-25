namespace TheStockKeeper.Application.Common;

using TheStockKeeper.Domain.Common.Results;

public interface IUnitOfWork
{
    Task<Result> SaveChangesAsync(CancellationToken ct);
}
