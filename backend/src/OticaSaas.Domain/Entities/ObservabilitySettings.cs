using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class ObservabilitySettings
{
    [Key]
    public Guid Id { get; set; }

    public Guid? TenantId { get; set; } // null = Global threshold override

    public int MaxQueueLatencyMs { get; set; } = 5000;
    public int MaxDlqCount { get; set; } = 5;
    public double MaxErrorRatePercent { get; set; } = 5.0; // 5%
    public int MaxDatabaseLatencyMs { get; set; } = 500;

    // Navigation
    public Tenant? Tenant { get; set; }
}
