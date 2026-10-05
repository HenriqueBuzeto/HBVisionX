namespace OticaSaas.Domain.Entities;

public sealed class DataMigrationEntityMap : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid MigrationJobId { get; set; }
    public string SourceSystem { get; set; } = "LEGACY_POSTGRES";
    public string SourceTable { get; set; } = string.Empty;
    public string SourceId { get; set; } = string.Empty;
    public string? SourceHash { get; set; }

    public string TargetEntityType { get; set; } = string.Empty;
    public Guid TargetEntityId { get; set; }

    public DateTimeOffset ImportedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastReimportedAt { get; set; }

    public string? LegacyRawTaxId { get; set; }
    public string? TaxIdValidationResult { get; set; }

    public bool IsCreatedByMigration { get; set; } = true;
}
