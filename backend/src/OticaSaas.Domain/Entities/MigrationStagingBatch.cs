namespace OticaSaas.Domain.Entities;

public sealed class MigrationStagingBatch : BaseEntity
{
    public Guid MigrationJobId { get; set; }
    public Guid MigrationTableMappingId { get; set; }

    public string Status { get; set; } = "created";

    public DateTimeOffset CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public MigrationJob? MigrationJob { get; set; }
    public MigrationTableMapping? MigrationTableMapping { get; set; }

    public Guid TenantId { get; set; }

    public ICollection<MigrationStagingRow> Rows { get; set; } = [];
}
