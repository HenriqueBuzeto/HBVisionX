namespace OticaSaas.Domain.Entities;

public class ProfilePermission
{
    public Guid TenantId { get; set; }
    public Guid ProfileId { get; set; }
    public Guid PermissionId { get; set; }

    public string AccessMode { get; set; } = "allow";
    public decimal? LimitValue { get; set; }
    public string? LimitPayload { get; set; }

    public Profile Profile { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}
