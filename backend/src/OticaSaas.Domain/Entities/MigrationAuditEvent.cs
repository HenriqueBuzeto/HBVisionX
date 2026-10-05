using System;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationAuditEvent : TenantEntity
{
    public Guid MigrationJobId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid PerformedByUserId { get; set; }
    public DateTimeOffset PerformedAt { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DetailsJson { get; set; }

    public MigrationJob? MigrationJob { get; set; }
}
