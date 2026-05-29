namespace OticaSaas.Domain.Entities;

public class UserProfile
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public Guid ProfileId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public User User { get; set; } = null!;
    public Profile Profile { get; set; } = null!;
}
