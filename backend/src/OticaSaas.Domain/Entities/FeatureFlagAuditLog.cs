using System;

namespace OticaSaas.Domain.Entities;

public sealed class FeatureFlagAuditLog : BaseEntity
{
    public string FeatureFlagKey { get; set; } = string.Empty;
    public string ChangedBy { get; set; } = string.Empty;
    public string OldValue { get; set; } = string.Empty;
    public string NewValue { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
