using System;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationQuarantineRecord : TenantEntity
{
    public Guid TargetBranchId { get; set; }
    public Guid MigrationJobId { get; set; }
    public Guid DryRunId { get; set; }
    public Guid BatchId { get; set; }

    public string SourceTableName { get; set; } = string.Empty;
    public string SourcePrimaryKey { get; set; } = string.Empty;

    public string TargetEntity { get; set; } = string.Empty;
    public string TargetField { get; set; } = string.Empty;

    public string OriginalValueMasked { get; set; } = string.Empty;
    public string TransformedValueMasked { get; set; } = string.Empty;

    public string ErrorCode { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string Severity { get; set; } = "error";
    public string SuggestedAction { get; set; } = string.Empty;

    public string ResolutionStatus { get; set; } = "Pending"; // Pending, Resolved, Ignored
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public Guid? ResolvedByUserId { get; set; }
}
