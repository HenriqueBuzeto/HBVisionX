using System;

namespace OticaSaas.Domain.Entities;

public sealed class InternalAdminAuditLog : BaseEntity
{
    public Guid? InternalAdminUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string TargetEntity { get; set; } = string.Empty;
    public string TargetId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string OldValues { get; set; } = string.Empty; // JSON format
    public string NewValues { get; set; } = string.Empty; // JSON format
}
