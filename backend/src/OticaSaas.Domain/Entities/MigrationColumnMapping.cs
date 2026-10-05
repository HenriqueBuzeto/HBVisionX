namespace OticaSaas.Domain.Entities;

public sealed class MigrationColumnMapping : BaseEntity
{
    public Guid MigrationTableMappingId { get; set; }

    public Guid MigrationSourceColumnId { get; set; }

    public string SourceColumnName { get; set; } = string.Empty;
    public string TargetColumnName { get; set; } = string.Empty;

    public double Confidence { get; set; }
    public string Status { get; set; } = "suggested";

    public MigrationTableMapping? MigrationTableMapping { get; set; }
    public MigrationSourceColumn? MigrationSourceColumn { get; set; }

    public Guid TenantId { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string? TransformationRule { get; set; }
}
