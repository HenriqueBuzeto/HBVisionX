using System;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationTemplate : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string SourceSystemName { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public ICollection<MigrationTemplateTableMapping> TableMappings { get; set; } = [];

    public ICollection<MigrationTemplateColumnMapping> ColumnMappings { get; set; } = [];
}
