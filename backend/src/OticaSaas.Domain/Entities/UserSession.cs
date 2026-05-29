namespace OticaSaas.Domain.Entities;

public class UserSession : TenantEntity
{
    public Guid UserId { get; set; }
    public Guid? RefreshTokenId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceName { get; set; }

    public User User { get; set; } = null!;
}
