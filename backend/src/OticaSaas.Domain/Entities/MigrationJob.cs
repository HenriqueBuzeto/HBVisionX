using System.Text.Json;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationJob : BaseEntity
{
    public Guid TargetTenantId { get; set; }
    public Guid TargetBranchId { get; set; }

    public Guid CreatedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public string Status { get; set; } = "draft";

    public string? Title { get; set; }
    public string? Notes { get; set; }

    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }

    public bool RollbackAvailable { get; set; }
    public DateTimeOffset? RolledBackAt { get; set; }

    public JsonDocument? Summary { get; set; }
}
