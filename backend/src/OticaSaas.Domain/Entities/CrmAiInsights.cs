namespace OticaSaas.Domain.Entities;

public sealed class CrmAiInsights
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }

    // Insight content
    public string Category { get; set; } = string.Empty; // behavior, campaign, response, sales, risk, opportunity
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Recommendation { get; set; } // actionable suggestion
    public string? Data { get; set; } // JSON with supporting data

    // Metrics
    public decimal? ImpactScore { get; set; } // 0-100: how significant this insight is
    public int? AffectedCustomers { get; set; } // how many customers this applies to
    public decimal? PotentialRevenue { get; set; } // estimated revenue impact

    // Status
    public string Status { get; set; } = "pending"; // pending, reviewed, dismissed, actioned
    public bool IsActionable { get; set; } = true;
    public int Priority { get; set; } = 50; // 0-100

    // Metadata
    public string? GeneratedBy { get; set; } // ai, system, manual
    public DateTimeOffset GeneratedAt { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTimeOffset? DismissedAt { get; set; }
    public Guid? DismissedBy { get; set; }
}
