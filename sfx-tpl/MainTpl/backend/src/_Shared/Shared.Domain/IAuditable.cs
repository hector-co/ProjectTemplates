namespace Shared.Domain;

public interface IAuditable
{
    Guid Guid { get; }
    DateTimeOffset? CreatedAt { get; set; }
    string? CreatedBy { get; set; }
    DateTimeOffset? UpdatedAt { get; set; }
    string? UpdatedBy { get; set; }
    bool Deleted { get; set; }
    DateTimeOffset? DeletedAt { get; set; }
    string DeletedBy { get; set; }
}

public abstract class Auditable : IAuditable
{
    public Guid Guid { get; private set; } = Guid.CreateVersion7();
    public DateTimeOffset? CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool Deleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public string DeletedBy { get; set; } = string.Empty;
}

public abstract class AuditableEntity<TId> : Auditable, IEntity<TId>
{
    public TId Id { get; protected set; } = default!;
}

public abstract class AuditableEntity : AuditableEntity<int>, IEntity;