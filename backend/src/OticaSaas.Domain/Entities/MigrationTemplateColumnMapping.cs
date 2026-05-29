using System;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationTemplateColumnMapping : BaseEntity
{
    public Guid MigrationTemplateId { get; set; }

    public string SourceTableName { get; set; } = string.Empty;

    public string TargetTableName { get; set; } = string.Empty;

    public string SourceColumnName { get; set; } = string.Empty;

    public string TargetColumnPath { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public Guid CreatedByUserId { get; set; }

    public MigrationTemplate? MigrationTemplate { get; set; }
}
