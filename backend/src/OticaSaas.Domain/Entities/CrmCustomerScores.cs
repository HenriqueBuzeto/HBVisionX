namespace OticaSaas.Domain.Entities;

public sealed class CrmCustomerScores
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }

    // RFM Analysis
    public decimal RecencyScore { get; set; } // 0-100: days since last purchase (higher = more recent)
    public decimal FrequencyScore { get; set; } // 0-100: number of purchases (higher = more frequent)
    public decimal MonetaryScore { get; set; } // 0-100: total spend (higher = more valuable)

    // Engagement
    public decimal EngagementScore { get; set; } // 0-100: message response rate, interactions
    public int MessagesSent { get; set; }
    public int MessagesResponded { get; set; }

    // Risk Analysis
    public decimal RiskScore { get; set; } // 0-100: higher = higher risk of churn
    public string? RiskReason { get; set; } // no_response, low_spend, long_inactive, etc.
    public int DaysSinceLastContact { get; set; }

    // Repurchase Prediction
    public decimal RepurchaseScore { get; set; } // 0-100: probability of next purchase
    public decimal LifetimeValue { get; set; } // predicted total value
    public decimal AverageTicket { get; set; }
    public int PurchaseCount { get; set; }
    public decimal TotalSpent { get; set; }

    // Metadata
    public DateTimeOffset LastCalculatedAt { get; set; }
    public DateTimeOffset? LastPurchaseAt { get; set; }
    public DateTimeOffset? LastContactAt { get; set; }

    // Navigation properties
    public Customer Customer { get; set; } = null!;
}
