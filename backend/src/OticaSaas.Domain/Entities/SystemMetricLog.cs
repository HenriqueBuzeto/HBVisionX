using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class SystemMetricLog
{
    [Key]
    public Guid Id { get; set; }

    public Guid? TenantId { get; set; }

    [Required]
    [MaxLength(100)]
    public string MetricName { get; set; } = string.Empty; // db.connections, queue.backlog, api.latency

    public double Value { get; set; }

    public DateTimeOffset Timestamp { get; set; }

    public bool IsAlert { get; set; } = false;
    public string? AlertMessage { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
}
