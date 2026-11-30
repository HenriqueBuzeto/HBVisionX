namespace OticaSaas.Domain.Entities;

public class RefreshToken : BaseEntity, OticaSaas.Domain.Common.ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public User User { get; set; } = null!;
}
