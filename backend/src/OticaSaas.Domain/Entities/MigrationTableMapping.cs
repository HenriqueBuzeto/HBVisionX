namespace OticaSaas.Domain.Entities;

public sealed class MigrationTableMapping : BaseEntity
{
    public Guid MigrationJobId { get; set; }

    public Guid MigrationSourceTableId { get; set; }

    public string TargetTable { get; set; } = string.Empty;

    public string Confidence { get; set; } = "low";
    public string Status { get; set; } = "suggested";

    public DateTimeOffset CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }

    public MigrationJob? MigrationJob { get; set; }
    public MigrationSourceTable? MigrationSourceTable { get; set; }

    public ICollection<MigrationColumnMapping> ColumnMappings { get; set; } = [];
}
