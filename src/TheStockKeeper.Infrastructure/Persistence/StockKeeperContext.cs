using Microsoft.EntityFrameworkCore;
using Npgsql;
using TheStockKeeper.Application.Common;
using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.People;
using TheStockKeeper.Infrastructure.Persistence.Configurations;

namespace TheStockKeeper.Infrastructure.Persistence;

internal sealed class StockKeeperContext(DbContextOptions<StockKeeperContext> options)
    : DbContext(options),
        IUnitOfWork
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // one line per entity; a missing line fails loudly at the first Set<T>()
        modelBuilder.ApplyConfiguration(new PersonConfiguration());
        modelBuilder.ApplyConfiguration(new ProductConfiguration());
        IgnoreDomainEventsFromAggregateRoots(modelBuilder);
    }

    // Events record what happened in a request; they're dispatched, never stored. One explicit line for every root,
    // instead of relying on a convention happening to leave the collection out.
    private static void IgnoreDomainEventsFromAggregateRoots(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IAggregateRoot).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType).Ignore(nameof(IAggregateRoot.DomainEvents));
            }
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        TouchChangedAggregates();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    private void TouchChangedAggregates()
    {
        foreach (var entry in ChangeTracker.Entries<IAggregateRoot>())
        {
            if (entry.State is EntityState.Unchanged && entry.Entity.DomainEvents.Count is not 0)
            {
                entry.State = EntityState.Modified;
            }
        }
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        TouchChangedAggregates();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    async Task<Result> IUnitOfWork.SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
            when (ex is DbUpdateConcurrencyException
                || ex.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            return new Conflict(PersistenceErrors.Conflict);
        }

        return new Success();
    }
}
