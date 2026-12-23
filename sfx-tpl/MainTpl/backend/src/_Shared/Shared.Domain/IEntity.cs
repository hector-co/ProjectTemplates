namespace Shared.Domain;

public interface IEntity
{
    public Guid Guid { get; }
}

public interface IEntity<TId> : IEntity
{
    public TId Id { get; }
}
