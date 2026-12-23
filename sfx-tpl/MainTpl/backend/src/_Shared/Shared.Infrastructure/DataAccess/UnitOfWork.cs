using Shared.Domain;

namespace Shared.Infrastructure.DataAccess;

public class UnitOfWork(IDbContext context) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public Task BeginTransaction(CancellationToken cancellationToken = default) =>
        context.BeginTransaction(cancellationToken);

    public Task CommitTransaction(CancellationToken cancellationToken = default) =>
        context.CommitTransaction(cancellationToken);

    public Task RollbackTransaction(CancellationToken cancellationToken = default) =>
        context.RollbackTransaction(cancellationToken);
}
