namespace OticaSaas.Domain.Entities;

public sealed class MigrationImportedEntity : BaseEntity
{
    public Guid MigrationJobId { get; set; }

    public Guid? MigrationStagingRowId { get; set; }

    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }

    public DateTimeOffset ImportedAt { get; set; }
    public Guid ImportedByUserId { get; set; }

    public MigrationJob? MigrationJob { get; set; }
    public MigrationStagingRow? MigrationStagingRow { get; set; }
}
