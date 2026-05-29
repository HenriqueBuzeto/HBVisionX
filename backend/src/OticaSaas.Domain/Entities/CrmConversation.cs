namespace OticaSaas.Domain.Entities;

public sealed class CrmConversation
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }

    public string Channel { get; set; } = "whatsapp"; // whatsapp, phone, email
    public string PhoneNumber { get; set; } = string.Empty;

    public string Status { get; set; } = "open"; // open, waiting, in_progress, resolved, closed
    public string Priority { get; set; } = "normal"; // low, normal, high, urgent

    public Guid? AssignedToUserId { get; set; }
    public Guid? LastMessageId { get; set; }

    public int MessageCount { get; set; } = 0;
    public DateTimeOffset LastMessageAt { get; set; }
    public DateTimeOffset LastActivityAt { get; set; }

    public string? Classification { get; set; } // interested, not_interested, question, complaint, later
    public decimal? EstimatedValue { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }

    // Navigation properties
    public Customer Customer { get; set; } = null!;
    public User? AssignedToUser { get; set; }
    public ICollection<CrmMessage> Messages { get; set; } = new List<CrmMessage>();
}
