using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class CustomerSupportMessage
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid ConversationId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Sender { get; set; } = "customer"; // customer, staff

    [Required]
    public string MessageText { get; set; } = string.Empty;

    public DateTimeOffset? ReadAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public CustomerSupportConversation? Conversation { get; set; }
}
