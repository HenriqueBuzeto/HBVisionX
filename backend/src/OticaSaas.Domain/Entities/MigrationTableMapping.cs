namespace OticaSaas.Domain.Entities;

public sealed class MigrationTableMapping : BaseEntity
{
    public Guid MigrationJobId { get; set; }

    public Guid MigrationSourceTableId { get; set; }

    public string SourceTableName { get; set; } = string.Empty;
    public string TargetTableName { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public string RiskLevel { get; set; } = "low";
    public string Status { get; set; } = "suggested";

    public DateTimeOffset CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }

    public MigrationJob? MigrationJob { get; set; }
    public MigrationSourceTable? MigrationSourceTable { get; set; }

    public Guid TenantId { get; set; }

    public ICollection<MigrationColumnMapping> ColumnMappings { get; set; } = [];
}
