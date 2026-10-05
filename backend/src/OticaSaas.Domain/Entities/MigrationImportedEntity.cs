namespace OticaSaas.Domain.Entities;

public sealed class MigrationImportedEntity : BaseEntity
{
    public Guid MigrationJobId { get; set; }

    public Guid? MigrationStagingRowId { get; set; }

    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string ImportedHash { get; set; } = string.Empty;

    public DateTimeOffset ImportedAt { get; set; }
    public Guid ImportedByUserId { get; set; }

    public MigrationJob? MigrationJob { get; set; }
    public MigrationStagingRow? MigrationStagingRow { get; set; }

    public Guid TenantId { get; set; }
    public string? SourceTableName { get; set; }
    public string? SourcePrimaryKey { get; set; }
    public string? TargetTableName { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string? TargetRecordId { get => EntityId.ToString(); set { if (Guid.TryParse(value, out var g)) EntityId = g; } }
}
