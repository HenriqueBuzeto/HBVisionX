namespace OticaSaas.Domain.Entities;

public sealed class CrmCampaign
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Type { get; set; } = "custom"; // custom, revision_6m, revision_12m, lente_replace, vip_inactive, insurance_low, risk_recovery

    public string Status { get; set; } = "draft"; // draft, active, paused, completed, cancelled

    // Targeting rules
    public string? SegmentId { get; set; }
    public int? MinDaysSinceLastPurchase { get; set; }
    public int? MaxDaysSinceLastPurchase { get; set; }
    public decimal? MinLifetimeValue { get; set; }
    public decimal? MinRiskScore { get; set; }
    public decimal? MaxRiskScore { get; set; }
    public string? HasInsurance { get; set; } // true, false, null (any)

    // Campaign schedule
    public DateTimeOffset? StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }

    // Protection rules
    public int MaxDailySends { get; set; } = 100;
    public int CooldownDaysPerCustomer { get; set; } = 30;
    public bool RequiresHumanApproval { get; set; } = false;
    public int? QuietHourStart { get; set; } // 0-23
    public int? QuietHourEnd { get; set; } // 0-23

    // Message template
    public string MessageTemplate { get; set; } = string.Empty;
    public bool UseNbaMessage { get; set; } = false; // Use Next Best Action for message decision
    public string Channel { get; set; } = "whatsapp"; // whatsapp, phone, email

    // Idempotency
    public string? IdempotencyKey { get; set; }

    // Metrics
    public int TotalTargets { get; set; } = 0;
    public int SentMessages { get; set; } = 0;
    public int DeliveredMessages { get; set; } = 0;
    public int ReadMessages { get; set; } = 0;
    public decimal? GeneratedRevenue { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    // Navigation properties
    public ICollection<CrmCampaignTarget> Targets { get; set; } = new List<CrmCampaignTarget>();
    public ICollection<CrmCampaignExecution> Executions { get; set; } = new List<CrmCampaignExecution>();
}
