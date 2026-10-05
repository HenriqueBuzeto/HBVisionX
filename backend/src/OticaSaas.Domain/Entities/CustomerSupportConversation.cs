using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class CustomerSupportConversation
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "open"; // open, waiting_customer, waiting_staff, closed

    public Guid? AssignedUserId { get; set; }

    public DateTimeOffset LastMessageAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public Customer? Customer { get; set; }
    public User? AssignedUser { get; set; }
}
