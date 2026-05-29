namespace OticaSaas.Domain.Entities;

public sealed class CrmMessage
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ConversationId { get; set; }
    public Guid CustomerId { get; set; }

    public string Direction { get; set; } = string.Empty; // inbound, outbound
    public string Channel { get; set; } = "whatsapp"; // whatsapp, phone, email

    public string Content { get; set; } = string.Empty;
    public string? ExternalMessageId { get; set; } // WhatsApp message ID from provider

    public string Status { get; set; } = "sent"; // sent, delivered, read, failed
    public string? ErrorMessage { get; set; }

    public string? Classification { get; set; } // interested, not_interested, question, complaint, later
    public decimal? ClassificationConfidence { get; set; }

    public bool IsAutomated { get; set; } = false;
    public Guid? AutomationId { get; set; }
    public Guid? SentByUserId { get; set; }

    public DateTimeOffset SentAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    // Navigation properties
    public CrmConversation Conversation { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public User? SentByUser { get; set; }
}
