using System;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationApprovalInvalidation : TenantEntity
{
    public Guid MigrationJobId { get; set; }
    public string PreviousPlanHash { get; set; } = string.Empty;
    public string NewPlanHash { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public Guid InvalidatedByUserId { get; set; }
    public Guid? CorrelationId { get; set; }
    public DateTimeOffset InvalidatedAt { get; set; }

    public MigrationJob? MigrationJob { get; set; }
}
