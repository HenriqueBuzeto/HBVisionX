using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class CommunicationTemplate
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Channel { get; set; } = string.Empty; // whatsapp, email, sms

    [Required]
    [MaxLength(100)]
    public string EventType { get; set; } = string.Empty; // workorder.ready_for_delivery, customer.birthday, etc.

    [MaxLength(200)]
    public string? Subject { get; set; }

    [Required]
    public string Body { get; set; } = string.Empty;

    public string VariablesJson { get; set; } = "[]";

    public bool IsActive { get; set; } = true;

    // Governance & A/B testing
    public int Version { get; set; } = 1;
    public bool IsApproved { get; set; } = true;
    public string Variant { get; set; } = "A"; // A or B
    public bool ABTestActive { get; set; } = false;
    public double TrafficSplitRatio { get; set; } = 0.50;

    public DateTimeOffset CreatedAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
}
