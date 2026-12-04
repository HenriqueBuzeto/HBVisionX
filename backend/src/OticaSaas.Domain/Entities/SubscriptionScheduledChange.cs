using System;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Mudança de plano agendada para o próximo ciclo de faturamento.
/// Ex: upgrade/downgrade solicitado a 10 dias da renovação mantém o plano atual e ativa no próximo ciclo.
/// </summary>
public sealed class SubscriptionScheduledChange : AuditableEntity
{
    public Guid BranchSubscriptionId { get; set; }

    public string FromPlanCode { get; set; } = string.Empty;
    public string ToPlanCode { get; set; } = string.Empty;

    public decimal NewBasePrice { get; set; }

    public DateTimeOffset RequestedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateOnly EffectiveDate { get; set; }

    /// <summary>
    /// pending, applied, canceled
    /// </summary>
    public string Status { get; set; } = "pending";

    public string? Reason { get; set; }
    public Guid? RequestedByUserId { get; set; }

    public DateTimeOffset? AppliedAt { get; set; }

    // Relações
    public BranchSubscription BranchSubscription { get; set; } = null!;
}
