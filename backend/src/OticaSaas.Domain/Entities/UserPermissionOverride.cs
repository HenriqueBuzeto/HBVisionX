namespace OticaSaas.Domain.Entities;

public class UserPermissionOverride
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public Guid PermissionId { get; set; }

    public string AccessMode { get; set; } = "deny";
    public decimal? LimitValue { get; set; }
    public string? LimitPayload { get; set; }
    public string? Reason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public User User { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}
