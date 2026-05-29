namespace OticaSaas.Domain.Entities;

public sealed class CrmCustomerSegment
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Criteria { get; set; } // JSON with segment criteria (filters)
    public int CustomerCount { get; set; } = 0; // Cached count
    public bool IsActive { get; set; } = true;
    public bool IsDynamic { get; set; } = true; // Dynamic segments recalculate automatically
    public DateTimeOffset LastCalculatedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
