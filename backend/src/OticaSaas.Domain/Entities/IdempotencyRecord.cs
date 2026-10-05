namespace OticaSaas.Domain.Entities;

public sealed class IdempotencyRecord : TenantEntity
{
    public Guid BranchId { get; set; }
    public Guid UserId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public string Route { get; set; } = string.Empty;
    public string RequestHash { get; set; } = string.Empty;
    public string? ResponsePayload { get; set; }
    public int ResponseStatusCode { get; set; }
    public string Status { get; set; } = "processing";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset LockedUntil { get; set; }
}
