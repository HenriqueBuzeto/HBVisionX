namespace OticaSaas.Domain.Entities;

public sealed class MigrationColumnMapping : BaseEntity
{
    public Guid MigrationTableMappingId { get; set; }

    public Guid MigrationSourceColumnId { get; set; }

    public string TargetColumn { get; set; } = string.Empty;

    public string Confidence { get; set; } = "low";
    public string Status { get; set; } = "suggested";

    public MigrationTableMapping? MigrationTableMapping { get; set; }
    public MigrationSourceColumn? MigrationSourceColumn { get; set; }
}
