using System;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationProject : BaseEntity
{
    public Guid TenantId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string LegacySystemName { get; set; } = string.Empty;
    public string Status { get; set; } = "pending_mapping"; // pending_mapping, in_validation, approved, running, completed, rolled_back, failed
    public Guid CreatedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
