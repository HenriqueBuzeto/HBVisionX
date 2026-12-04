using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Assinatura/licença individual de uma Filial (BranchId) dentro de um Tenant.
/// Cada loja tem seu plano contratado, ciclo e situação de acesso.
/// </summary>
public sealed class BranchSubscription : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid? LegalEntityId { get; set; }
    public Guid? ContractId { get; set; }

    /// <summary>
    /// BASIC, PRO, ENTERPRISE
    /// </summary>
    public string PlanCode { get; set; } = "BASIC";

    /// <summary>
    /// active, past_due, suspended, canceled, trial
    /// </summary>
    public string Status { get; set; } = "active";

    /// <summary>
    /// Preço base mensal contratado da licença (ex: 299.00 para Basic, 499.00 para Pro)
    /// </summary>
    public decimal BaseMonthlyPrice { get; set; }

    /// <summary>
    /// Desconto percentual aplicado à licença (ex: 10.00% para 2ª/3ª loja da rede ou até 100.00% promocional)
    /// </summary>
    public decimal DiscountPercentage { get; set; }

    /// <summary>
    /// Valor líquido mensal faturado para esta filial: BaseMonthlyPrice * (1 - DiscountPercentage/100)
    /// </summary>
    public decimal FinalMonthlyPrice { get; set; }

    /// <summary>
    /// Tipo de desconto comercial: standard, permanent, temporary, single_cycle, negotiated_fixed
    /// </summary>
    public string CommercialDiscountType { get; set; } = "standard";

    /// <summary>
    /// Data limite de expiração do desconto temporário/promocional (após esta data retorna ao preço base contratado)
    /// </summary>
    public DateOnly? CommercialDiscountExpiresAt { get; set; }

    /// <summary>
    /// Quantidade de ciclos/mensalidades restantes com o desconto especial (ex: 1 para pontual, 3 para trimestre)
    /// </summary>
    public int? CommercialDiscountRemainingCycles { get; set; }

    /// <summary>
    /// Identificador do administrador ou supervisor que aprovou formalmente a condição comercial
    /// </summary>
    public Guid? CommercialDiscountApprovedBy { get; set; }

    /// <summary>
    /// Justificativa comercial da concessão do desconto
    /// </summary>
    public string? CommercialDiscountReason { get; set; }

    /// <summary>
    /// Código do cupom aplicado à assinatura
    /// </summary>
    public string? AppliedCouponCode { get; set; }

    /// <summary>
    /// Ordem da filial dentro do grupo para cálculo do desconto progressivo (1 = loja base, 2, 3...)
    /// </summary>
    public int NetworkStorePosition { get; set; } = 1;

    public DateOnly CurrentPeriodStart { get; set; }
    public DateOnly CurrentPeriodEnd { get; set; }
    public DateOnly NextBillingDate { get; set; }

    // Concorrência Otimista OCC
    public long ConcurrencyToken { get; set; } = 1;

    // Relações
    public Branch Branch { get; set; } = null!;
    public PlatformLegalEntity? LegalEntity { get; set; }
    public SaasContract? Contract { get; set; }
    public ICollection<SubscriptionScheduledChange> ScheduledChanges { get; set; } = [];
}
