namespace OticaSaas.Domain.Entities;

public sealed class CustomerBlock : AuditableEntity
{
    public Guid CustomerId { get; set; }

    public string BlockType { get; set; } = "manual";
    public string? Reason { get; set; }
    public string Severity { get; set; } = "warning";

    public DateTimeOffset? StartsAt { get; set; }
    public DateTimeOffset? EndsAt { get; set; }

    public Guid? CreatedByUserId { get; set; }
    public Guid? ReleasedByUserId { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }

    public bool Active { get; set; } = true;

    public Customer? Customer { get; set; }
}
