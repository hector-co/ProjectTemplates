using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.DataAccess;

namespace [[ApplicationName]].DataAceess;

public sealed class [[ApplicationName]]Context(
    DbContextOptions<[[ApplicationName]]Context> options,
    IEnumerable<IModuleEntityConfiguration> moduleConfigurations) : DbContext(options), IDbContext
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var configuration in moduleConfigurations)
            configuration.Configure(modelBuilder);
    }

    public Task MigrateAsync(CancellationToken cancellationToken = default) => Database.MigrateAsync(cancellationToken);

    public async Task BeginTransaction(CancellationToken cancellationToken = default) =>
        await Database.BeginTransactionAsync(cancellationToken);

    public Task CommitTransaction(CancellationToken cancellationToken = default) =>
        Database.CommitTransactionAsync(cancellationToken);

    public Task RollbackTransaction(CancellationToken cancellationToken = default) =>
        Database.RollbackTransactionAsync(cancellationToken);
}