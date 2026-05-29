namespace OticaSaas.Domain.Entities;

public sealed class CrmCampaignTarget
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid CampaignId { get; set; }
    public Guid CustomerId { get; set; }

    public string Status { get; set; } = "pending"; // pending, queued, sent, delivered, read, failed, skipped
    public string? SkipReason { get; set; }

    public string PhoneNumber { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public string? ExternalMessageId { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }

    // Processing lock to prevent parallel processing
    public DateTimeOffset? ProcessingAt { get; set; }

    public bool RequiresHumanApproval { get; set; } = false;
    public Guid? AssignedToUserId { get; set; }

    public decimal? EstimatedValue { get; set; }
    public decimal? ActualRevenue { get; set; }

    // Conversion tracking
    public DateTimeOffset? ConvertedAt { get; set; }
    public Guid? ConversionSaleId { get; set; }
    public string? ConversionSource { get; set; } // campaign, automation, manual

    public int RetryCount { get; set; } = 0;
    public DateTimeOffset? NextRetryAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    // Navigation properties
    public CrmCampaign Campaign { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public User? AssignedToUser { get; set; }
}
