namespace OticaSaas.Domain.Entities;

public sealed class CrmCampaignExecution
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid CampaignId { get; set; }

    public string Status { get; set; } = "pending"; // pending, running, completed, failed

    public int TotalTargets { get; set; } = 0;
    public int ProcessedTargets { get; set; } = 0;
    public int SentMessages { get; set; } = 0;
    public int FailedMessages { get; set; } = 0;
    public int SkippedTargets { get; set; } = 0;

    // ROI metrics
    public decimal TotalRevenueGenerated { get; set; } = 0;
    public int ConvertedCount { get; set; } = 0;
    public decimal ConversionRate { get; set; } = 0;

    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    // Navigation properties
    public CrmCampaign Campaign { get; set; } = null!;
}
