namespace OticaSaas.Domain.Entities;

public sealed class MigrationSourceColumn : BaseEntity
{
    public Guid MigrationSourceTableId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? DataType { get; set; }
    public bool Nullable { get; set; }

    public MigrationSourceTable? MigrationSourceTable { get; set; }
}
