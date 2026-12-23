namespace Shared.Domain;

public interface IRepository<TEntity, TId>
    where TEntity : class, IEntity
    where TId : notnull
{
    Task<TEntity?> GetByIdAsync(TId id, CancellationToken cancellationToken = default);
    void Add(TEntity entity);
    void Remove(TEntity entity);
}
