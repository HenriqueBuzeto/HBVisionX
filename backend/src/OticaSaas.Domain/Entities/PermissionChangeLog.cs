namespace OticaSaas.Domain.Entities;

public class PermissionChangeLog : TenantEntity
{
    public DateTimeOffset OccurredAt { get; set; }
    public Guid? ActorUserId { get; set; }
    public Guid? TargetUserId { get; set; }
    public Guid? TargetProfileId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? Before { get; set; }
    public string? After { get; set; }
}
