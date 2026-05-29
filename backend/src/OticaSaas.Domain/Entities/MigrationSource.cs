using System.Text.Json;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationSource : BaseEntity
{
    public Guid MigrationJobId { get; set; }

    public string SourceType { get; set; } = "csv";

    public string? FileName { get; set; }
    public string? ContentType { get; set; }
    public long? SizeBytes { get; set; }

    public string? StorageProvider { get; set; }
    public string? StorageKey { get; set; }

    public string Status { get; set; } = "registered";

    public DateTimeOffset CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset? DiscoveredAt { get; set; }

    public JsonDocument? ConnectionInfo { get; set; }

    public MigrationJob? MigrationJob { get; set; }
}
