namespace OticaSaas.Domain.Entities;

public class Permission : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }

    public string? Module { get; set; }
    public string? Resource { get; set; }
    public string? Action { get; set; }
    public string? DisplayName { get; set; }
    public int SortOrder { get; set; }

    public ICollection<ProfilePermission> ProfilePermissions { get; set; } = [];
}
