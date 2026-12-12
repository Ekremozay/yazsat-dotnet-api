namespace YazSat.Domain.Common;

public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; protected set; }
    public bool IsActive { get; protected set; } = true;
    public int RowVersion { get; protected set; } = 1;

    public bool IsDeleted => DeletedAt.HasValue;
    public void SoftDelete() { DeletedAt = DateTime.UtcNow; IsActive = false; }
    public void Restore()    { DeletedAt = null;             IsActive = true; }

    private readonly List<IDomainEvent> _events = [];
    public IReadOnlyList<IDomainEvent> DomainEvents => _events.AsReadOnly();
    protected void AddDomainEvent(IDomainEvent e) => _events.Add(e);
    public void ClearDomainEvents() => _events.Clear();
}

public interface IDomainEvent { Guid EventId { get; } DateTime OccurredAt { get; } }
public abstract record BaseDomainEvent : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
