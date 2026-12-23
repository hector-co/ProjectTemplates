using Mediator;

namespace Shared.Domain;

public abstract record BaseEvent : INotification
{
    public int Id { get; set; }
    public Guid Guid { get; set; }
}
