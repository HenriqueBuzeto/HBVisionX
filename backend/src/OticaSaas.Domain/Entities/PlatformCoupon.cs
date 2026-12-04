using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Cupom promocional de desconto para a contratação ou cobranças da plataforma HB Vision X.
/// Gerenciado exclusivamente pelo CEO e aplicável a clientes/redes específicos ou público geral.
/// </summary>
public sealed class PlatformCoupon : BaseEntity
{
    /// <summary>
    /// Código único do cupom em maiúsculo (ex: HBVISION50, INAUGURACAO100, PARCEIRO10).
    /// </summary>
    public string Code { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Tipo de desconto: "percentage" (porcentagem) ou "fixed" (valor direto em R$).
    /// </summary>
    public string DiscountType { get; set; } = "percentage";

    /// <summary>
    /// Valor do desconto (ex: 15.00 para 15% ou 100.00 para R$ 100,00).
    /// </summary>
    public decimal DiscountValue { get; set; }

    /// <summary>
    /// Número máximo de utilizações globais permitidas (null = ilimitado).
    /// </summary>
    public int? MaxUses { get; set; }

    /// <summary>
    /// Contador de utilizações já consumidas.
    /// </summary>
    public int UsesCount { get; set; } = 0;

    /// <summary>
    /// Quantidade de mensalidades/ciclos em que o desconto persistirá (1 = apenas na 1ª fatura, 3 = 3 meses, null = permanente enquanto o contrato durar).
    /// </summary>
    public int? DurationMonths { get; set; }

    /// <summary>
    /// Data de início da vigência do cupom.
    /// </summary>
    public DateOnly ValidFrom { get; set; }

    /// <summary>
    /// Data de validade/expiração do cupom (null = sem data limite).
    /// </summary>
    public DateOnly? ValidUntil { get; set; }

    /// <summary>
    /// Se preenchido, restringe a utilização exclusivamente ao CNPJ da empresa/entidade legal selecionada.
    /// </summary>
    public Guid? TargetLegalEntityId { get; set; }

    /// <summary>
    /// Se preenchido, restringe a utilização exclusivamente ao Tenant indicado.
    /// </summary>
    public Guid? TargetTenantId { get; set; }

    /// <summary>
    /// Restringe o cupom a um plano específico (ex: "BASIC", "PRO") ou null para qualquer plano.
    /// </summary>
    public string? TargetPlanCode { get; set; }

    /// <summary>
    /// Valor mínimo contratado ou da fatura para aplicação do cupom.
    /// </summary>
    public decimal? MinimumAmount { get; set; }

    /// <summary>
    /// Se o cupom está ativo para aplicação.
    /// </summary>
    public bool IsActive { get; set; } = true;

    // Metadados de auditoria
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? UpdatedBy { get; set; }

    // Relações
    public PlatformLegalEntity? TargetLegalEntity { get; set; }
    public Tenant? TargetTenant { get; set; }
}
