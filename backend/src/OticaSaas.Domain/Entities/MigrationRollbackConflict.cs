using System;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationRollbackConflict : TenantEntity
{
    public Guid MigrationJobId { get; set; }
    public string SourceTableName { get; set; } = string.Empty;
    public string SourcePrimaryKey { get; set; } = string.Empty;
    public string TargetRecordId { get; set; } = string.Empty;
    public string ConflictDetails { get; set; } = string.Empty;
    public DateTimeOffset DetectedAt { get; set; }
}
