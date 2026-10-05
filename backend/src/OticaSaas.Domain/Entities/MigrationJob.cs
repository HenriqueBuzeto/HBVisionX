using System.Text.Json;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationJob : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid TargetTenantId { get; set; }
    public Guid TargetBranchId { get; set; }
    public string? PlanHash { get; set; }

    public Guid CreatedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public string Status { get; set; } = "draft";

    public string? Title { get; set; }
    public string? Notes { get; set; }

    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }

    public bool RollbackAvailable { get; set; }
    public DateTimeOffset? RolledBackAt { get; set; }

    public string Mode { get; set; } = "APPEND_OR_MERGE"; // DRY_RUN, APPEND_OR_MERGE, REPLACE_MIGRATED_DATA
    public string? SourceFileName { get; set; }
    public string? SourceFileHash { get; set; }
    public string ParserVersion { get; set; } = "v2.0.0";
    public string MigrationVersion { get; set; } = "2026.09.10";

    public JsonDocument? Summary { get; set; }

    public ICollection<MigrationJobStateHistory> StateHistories { get; set; } = new List<MigrationJobStateHistory>();
}
