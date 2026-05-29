namespace OticaSaas.Domain.Entities;

public class UserScope : TenantEntity
{
    public Guid UserId { get; set; }
    public string ScopeType { get; set; } = string.Empty;
    public string ScopeKey { get; set; } = string.Empty;
    public string Status { get; set; } = "active";

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public User User { get; set; } = null!;
}
