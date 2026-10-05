using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class TenantCommunicationSettings
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public TimeOnly DefaultQuietHoursStart { get; set; } = new TimeOnly(21, 0);
    public TimeOnly DefaultQuietHoursEnd { get; set; } = new TimeOnly(8, 0);

    public bool EnableWhatsapp { get; set; } = true;
    public bool EnableEmail { get; set; } = true;
    public bool EnableSms { get; set; } = true;
    public bool EnableFallback { get; set; } = true;

    public int MaxRetries { get; set; } = 3;
    public int RetryIntervalMinutes { get; set; } = 15;

    // Navigation
    public Tenant? Tenant { get; set; }
}
