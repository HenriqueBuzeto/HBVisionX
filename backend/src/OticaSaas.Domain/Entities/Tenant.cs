namespace OticaSaas.Domain.Entities;

public class Tenant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "active";
    public string? CnpjRoot { get; set; }
    public string? BillingEmail { get; set; }
    public string? DomainSlug { get; set; }
    public string? InternalEmailDomain { get; set; }
    public string? PlanCode { get; set; }
    public string SubscriptionStatus { get; set; } = "trialing";
    public DateTimeOffset? TrialStartedAt { get; set; }
    public DateTimeOffset? TrialEndsAt { get; set; }
    public DateTimeOffset? NextBillingAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<Branch> Branches { get; set; } = [];

    public int GracePeriodDays { get; set; }

    public string? PilotTenantStatus { get; set; }
    
    public string? AccessRestrictionMode { get; set; } = "none";
}
