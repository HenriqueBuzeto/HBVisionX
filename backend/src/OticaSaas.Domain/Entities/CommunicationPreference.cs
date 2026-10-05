using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class CommunicationPreference
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }

    public bool AllowWhatsapp { get; set; } = true;
    public bool AllowEmail { get; set; } = true;
    public bool AllowSms { get; set; } = true;
    public bool AllowPush { get; set; } = true;

    // Optional customer specific quiet hours override
    public TimeOnly? QuietHoursStart { get; set; }
    public TimeOnly? QuietHoursEnd { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public Customer? Customer { get; set; }
}
