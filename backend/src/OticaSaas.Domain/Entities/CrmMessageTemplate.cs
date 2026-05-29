namespace OticaSaas.Domain.Entities;

public sealed class CrmMessageTemplate
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Channel { get; set; } = string.Empty; // whatsapp, email, sms
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty; // Supports variables: {{customerName}}, {{productName}}, etc.
    public bool IsActive { get; set; } = true;
    public string? Tags { get; set; } // Comma-separated tags
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
