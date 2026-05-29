namespace OticaSaas.Domain.Entities;

public class AuditEvent : BaseEntity
{
    public Guid TenantId { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public Guid? ActorUserId { get; set; }
    public Guid? BranchId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string? IpAddress { get; set; }
    public string? Source { get; set; }
    public string? Before { get; set; }
    public string? After { get; set; }
    public string? Metadata { get; set; }
}
