using System.Text.Json;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationError : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid MigrationJobId { get; set; }

    public Guid? MigrationStagingRowId { get; set; }
    public Guid? MigrationSourceTableId { get; set; }

    public string Stage { get; set; } = string.Empty;
    public string Severity { get; set; } = "error";
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; set; }

    public JsonDocument? Payload { get; set; }

    public MigrationJob? MigrationJob { get; set; }
    public MigrationStagingRow? MigrationStagingRow { get; set; }
    public MigrationSourceTable? MigrationSourceTable { get; set; }
}
