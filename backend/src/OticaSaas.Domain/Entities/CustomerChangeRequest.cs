namespace OticaSaas.Domain.Entities;

public class CustomerChangeRequest : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public string Status { get; set; } = "pending";
    public string RequestedChanges { get; set; } = "{}";
    public Guid? RequestedBy { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? ReviewNotes { get; set; }

    public Customer Customer { get; set; } = null!;
}
