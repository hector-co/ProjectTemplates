using System.ComponentModel.DataAnnotations.Schema;

namespace Shared.Domain;

public abstract class AggregateRoot<TId> : IEntity<TId>
{
    private readonly List<BaseEvent> _events = [];

    public TId Id { get; protected set; } = default!;
    public Guid Guid { get; protected set; } = Guid.NewGuid();

    protected void Publish(BaseEvent @event)
    {
        _events.Add(@event);
    }

    [NotMapped]
    public IEnumerable<BaseEvent> Events => _events.AsReadOnly();

    public void MarkAsCommitted()
    {
        _events.Clear();
    }
}

public abstract class AggregateRoot : AggregateRoot<int>, IEntity;
