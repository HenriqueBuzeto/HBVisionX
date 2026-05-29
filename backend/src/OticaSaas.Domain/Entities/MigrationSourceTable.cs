namespace OticaSaas.Domain.Entities;

public sealed class MigrationSourceTable : BaseEntity
{
    public Guid MigrationSourceId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }

    public long? EstimatedRowCount { get; set; }

    public string? DetectedDomain { get; set; }
    public string Confidence { get; set; } = "low";

    public bool Selected { get; set; }

    public MigrationSource? MigrationSource { get; set; }
    public ICollection<MigrationSourceColumn> Columns { get; set; } = [];
}
