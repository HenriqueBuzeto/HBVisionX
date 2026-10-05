using System;

namespace OticaSaas.Domain.Entities;

public sealed class SystemErrorEvent : BaseEntity
{
    public string Severity { get; set; } = "High"; // Low, Medium, High, Critical
    public string Source { get; set; } = string.Empty;
    public string ExceptionType { get; set; } = string.Empty;
    public string MessageSanitized { get; set; } = string.Empty;
    public string StackTraceHash { get; set; } = string.Empty;
    public Guid? TenantId { get; set; }
    public Guid? UserId { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public string TraceId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public bool IsResolved { get; set; }
    public string? ResolvedBy { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
}
