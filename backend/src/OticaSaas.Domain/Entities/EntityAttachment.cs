namespace OticaSaas.Domain.Entities;

public class EntityAttachment
{
    public Guid TenantId { get; set; }
    public Guid AttachmentId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Attachment Attachment { get; set; } = null!;
}
