namespace OticaSaas.Domain.Entities;

public sealed class SystemSchemaColumn : BaseEntity
{
    public Guid SystemSchemaTableId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? DataType { get; set; }
    public bool Nullable { get; set; }

    public bool RequiredForImport { get; set; }

    public int SortOrder { get; set; }

    public SystemSchemaTable? SystemSchemaTable { get; set; }
}
