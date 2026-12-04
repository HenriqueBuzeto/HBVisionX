using System;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Domain.Services;

/// <summary>
/// Motor de transição e agendamento de alteração de planos (ex: Basic -> Pro faltando 10 dias).
/// </summary>
public static class PlanTransitionEngine
{
    public sealed record ScheduleResult(
        bool Success,
        string Message,
        SubscriptionScheduledChange? ScheduledChange);

    /// <summary>
    /// Registra uma solicitação de mudança de plano.
    /// Se faltam dias para o término do ciclo, agenda para a data exata do início do próximo ciclo.
    /// Preserva o plano atual e a fatura do período vigente sem qualquer cobrança retroativa indevida.
    /// </summary>
    public static ScheduleResult ScheduleChange(
        BranchSubscription subscription,
        string targetPlanCode,
        DateOnly requestDate,
        Guid? requestedByUserId = null,
        string? reason = null)
    {
        if (subscription == null)
            return new ScheduleResult(false, "Assinatura não informada.", null);

        var normalizedTarget = targetPlanCode?.Trim().ToUpperInvariant() ?? string.Empty;
        if (normalizedTarget != CommercialPlanCatalog.PlanBasic &&
            normalizedTarget != CommercialPlanCatalog.PlanPro &&
            normalizedTarget != CommercialPlanCatalog.PlanEnterprise)
        {
            return new ScheduleResult(false, $"Plano de destino inválido: {targetPlanCode}", null);
        }

        if (subscription.PlanCode.Equals(normalizedTarget, StringComparison.OrdinalIgnoreCase))
        {
            return new ScheduleResult(false, "A assinatura já está no plano solicitado.", null);
        }

        // Determina a data efetiva (início do próximo ciclo)
        var effectiveDate = subscription.NextBillingDate;
        if (effectiveDate <= requestDate)
        {
            effectiveDate = requestDate.AddDays(1);
        }

        var newBasePrice = CommercialPlanCatalog.GetBasePrice(normalizedTarget);

        var change = new SubscriptionScheduledChange
        {
            TenantId = subscription.TenantId,
            BranchSubscriptionId = subscription.Id,
            FromPlanCode = subscription.PlanCode,
            ToPlanCode = normalizedTarget,
            NewBasePrice = newBasePrice,
            RequestedAt = DateTimeOffset.UtcNow,
            EffectiveDate = effectiveDate,
            Status = "pending",
            Reason = reason ?? $"Alteração solicitada de {subscription.PlanCode} para {normalizedTarget}",
            RequestedByUserId = requestedByUserId
        };

        return new ScheduleResult(true, $"Mudança de plano para {normalizedTarget} agendada com sucesso para {effectiveDate:dd/MM/yyyy}.", change);
    }

    /// <summary>
    /// Efetiva uma mudança agendada quando a data do ciclo chega.
    /// Atualiza o plano da assinatura, recalcula o preço mantendo descontos contratuais.
    /// </summary>
    public static bool ApplyScheduledChange(BranchSubscription subscription, SubscriptionScheduledChange change, DateOnly currentDate)
    {
        if (subscription == null || change == null) return false;
        if (change.Status != "pending") return false;
        if (currentDate < change.EffectiveDate) return false;

        subscription.PlanCode = change.ToPlanCode;
        subscription.BaseMonthlyPrice = change.NewBasePrice;

        // Recalcula valor final aplicando o desconto percentual existente da loja
        decimal multiplier = (100.00m - subscription.DiscountPercentage) / 100.00m;
        subscription.FinalMonthlyPrice = Math.Round(subscription.BaseMonthlyPrice * multiplier, 2, MidpointRounding.AwayFromZero);

        subscription.UpdatedAt = DateTimeOffset.UtcNow;
        subscription.ConcurrencyToken++;

        change.Status = "applied";
        change.AppliedAt = DateTimeOffset.UtcNow;
        change.UpdatedAt = DateTimeOffset.UtcNow;

        return true;
    }
}
