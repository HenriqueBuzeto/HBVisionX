namespace OticaSaas.Domain.Entities;

public sealed class SystemSchemaTable : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Module { get; set; }

    public int SortOrder { get; set; }

    public bool Active { get; set; } = true;

    public ICollection<SystemSchemaColumn> Columns { get; set; } = [];
}
