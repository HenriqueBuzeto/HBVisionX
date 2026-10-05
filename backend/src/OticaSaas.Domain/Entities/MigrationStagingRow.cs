using System.Text.Json;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationStagingRow : BaseEntity
{
    public Guid MigrationStagingBatchId { get; set; }

    public int RowNumber { get; set; }

    public JsonDocument Raw { get; set; } = JsonDocument.Parse("{}");
    public JsonDocument? Normalized { get; set; }

    public string Status { get; set; } = "staged";

    public DateTimeOffset CreatedAt { get; set; }

    public Guid MigrationJobId { get; set; }
    public Guid TenantId { get; set; }
    public string? ValidationStatus { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public string? SourceTable { get; set; }
    public string? SourcePrimaryKey { get; set; }

    public MigrationStagingBatch? MigrationStagingBatch { get; set; }
}
