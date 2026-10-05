using System;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationApproval : TenantEntity
{
    public Guid MigrationJobId { get; set; }
    public string PlanHash { get; set; } = string.Empty;
    public Guid ApproverUserId { get; set; }
    public string ApproverRole { get; set; } = string.Empty;
    public string Decision { get; set; } = "Approved";
    public string? Justification { get; set; }
    public DateTimeOffset ApprovedAt { get; set; }
    public string? AuthenticationContext { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }

    public MigrationJob? MigrationJob { get; set; }
}
