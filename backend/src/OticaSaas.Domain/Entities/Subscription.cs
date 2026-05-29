namespace OticaSaas.Domain.Entities;

public sealed class Subscription : AuditableEntity
{
    public string Status { get; set; } = "trialing";

    public DateTimeOffset? PastDueAt { get; set; }
    public DateTimeOffset? SuspendedAt { get; set; }
    public DateTimeOffset? ReactivatedAt { get; set; }

    public string PlanCode { get; set; } = "default";
    public decimal MonthlyAmount { get; set; }
    public string Currency { get; set; } = "BRL";

    public DateTimeOffset? TrialStartedAt { get; set; }
    public DateTimeOffset? TrialEndsAt { get; set; }

    public DateTimeOffset? CurrentPeriodStartedAt { get; set; }
    public DateTimeOffset? CurrentPeriodEndsAt { get; set; }

    public DateTimeOffset? NextBillingAt { get; set; }

    public DateTimeOffset? GraceUntil { get; set; }
    public DateTimeOffset? LastManualGraceAt { get; set; }

    public string Provider { get; set; } = "none";
    public string? ProviderSubscriptionId { get; set; }
}
