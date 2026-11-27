namespace TheStockKeeper.Application.Common;

using TheStockKeeper.Domain.Common.Results;

public interface ITransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}

public interface IUnitOfWork
{
    Task<Result> SaveChangesAsync(CancellationToken ct);

    // One database transaction around several statements (locks, saves). Disposing without committing rolls back.
    Task<ITransaction> BeginTransactionAsync(CancellationToken ct);
}
