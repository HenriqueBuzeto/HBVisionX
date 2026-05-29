using System.Text.Json;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationAuditLog : BaseEntity
{
    public Guid MigrationJobId { get; set; }

    public DateTimeOffset OccurredAt { get; set; }
    public Guid ActorUserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }

    public JsonDocument? Payload { get; set; }

    public MigrationJob? MigrationJob { get; set; }
}
