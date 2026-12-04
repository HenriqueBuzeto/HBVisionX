namespace OticaSaas.Domain.Entities;

public sealed class SubscriptionInvoice : AuditableEntity
{
    public Guid SubscriptionId { get; set; }

    public string Status { get; set; } = "open";

    public string Competence { get; set; } = string.Empty;

    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateTimeOffset? PaidAt { get; set; }

    public DateTimeOffset? OverdueAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public DateTimeOffset? LastNotificationSentAt { get; set; }

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BRL";

    public string Provider { get; set; } = "none";
    public string? ProviderInvoiceId { get; set; }

    public string? ProviderStatus { get; set; }
    public string? PaymentLinkUrl { get; set; }
    public string? BoletoUrl { get; set; }
    public string? PixCopyPaste { get; set; }

    public string? ProviderPayload { get; set; }

    public Subscription? Subscription { get; set; }
    public Tenant? Tenant { get; set; }

    public string? InvoiceNumber { get; set; }
    public string? BillingCycle { get; set; }
    public string? PixQrCode { get; set; }
    /// <summary>
    /// Classificação de liquidação: standard_payment, full_complimentary, partial_bonus, trust_release
    /// </summary>
    public string SettlementClassification { get; set; } = "standard_payment";

    // Evolução Multi-filial e CNPJ Enterprise (retrocompatível)
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }

    public Guid? LegalEntityId { get; set; }
    public PlatformLegalEntity? LegalEntity { get; set; }

    public Guid? BranchSubscriptionId { get; set; }
    public BranchSubscription? BranchSubscription { get; set; }

    // Snapshots históricos imutáveis (preserva rastreabilidade mesmo em exclusões lógicas)
    public decimal BaseAmount { get; set; }
    public decimal DiscountPercentage { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public string? PlanCodeSnapshot { get; set; }
    public string? LegalEntityCnpjSnapshot { get; set; }
    public string? LegalEntityRazaoSocialSnapshot { get; set; }
    public string? BranchNameSnapshot { get; set; }
    public string? AppliedCouponCode { get; set; }
}
