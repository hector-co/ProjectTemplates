using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using System.Linq.Expressions;

namespace Shared.Infrastructure.DataAccess;

public abstract class Repository<TEntity, TId, TKey>(IDbContext context, Func<TId, TKey> toKey) : IRepository<TEntity, TId>
    where TEntity : class, IEntity<TKey>
    where TId : notnull
    where TKey : notnull
{
    protected IDbContext Context { get; } = context;

    public virtual Task<TEntity?> GetByIdAsync(TId id, CancellationToken cancellationToken = default)
    {
        var key = toKey(id);
        var entity = Expression.Parameter(typeof(TEntity), "entity");
        var predicate = Expression.Lambda<Func<TEntity, bool>>(
            Expression.Equal(Expression.Property(entity, nameof(IEntity<TKey>.Id)), Expression.Constant(key, typeof(TKey))), entity);
        return Context.Set<TEntity>().FirstOrDefaultAsync(predicate, cancellationToken);
    }

    public void Add(TEntity entity) => Context.Add(entity);
    public virtual void Remove(TEntity entity) => Context.Remove(entity);
}

public abstract class Repository<TEntity, TId>(IDbContext context) : Repository<TEntity, TId, TId>(context, static id => id)
    where TEntity : class, IEntity<TId>
    where TId : notnull;