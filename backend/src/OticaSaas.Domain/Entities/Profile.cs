namespace OticaSaas.Domain.Entities;

public class Profile : TenantEntity
{
    public string Status { get; set; } = "active";
    public string Type { get; set; } = "mixed";
    public int HierarchyLevel { get; set; }
    public bool IsSystem { get; set; }
    public bool RequiresApprovalForSensitiveActions { get; set; }
    public Guid? InheritsProfileId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Notes { get; set; }
    public int GroupRevision { get; set; } = 1;
    public int Version { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<ProfilePermission> ProfilePermissions { get; set; } = [];
    public ICollection<UserProfile> UserProfiles { get; set; } = [];
}
