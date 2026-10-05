using System;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationRollbackPoint : BaseEntity
{
    public Guid MigrationProjectId { get; set; }
    public Guid BackupHistoryId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
