using System;
using System.Collections.Generic;
using System.Linq;

namespace OticaSaas.Domain.Services;

/// <summary>
/// Provedor e validador do catálogo de planos comerciais HB Vision X.
/// </summary>
public static class CommercialPlanCatalog
{
    public const string PlanBasic = "BASIC";
    public const string PlanPro = "PRO";
    public const string PlanEnterprise = "ENTERPRISE";

    public const decimal BasicMonthlyPrice = 299.00m;
    public const decimal ProMonthlyPrice = 499.00m;

    /// <summary>
    /// Retorna o valor base do plano.
    /// </summary>
    public static decimal GetBasePrice(string planCode)
    {
        return planCode?.ToUpperInvariant() switch
        {
            PlanBasic => BasicMonthlyPrice,
            PlanPro => ProMonthlyPrice,
            _ => BasicMonthlyPrice
        };
    }

    /// <summary>
    /// Lista de módulos e entitlements comprovadamente existentes no sistema por plano.
    /// Basic: Operação essencial de ótica.
    /// Pro: Recursos avançados de gestão.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string[]> PlanFeatures = new Dictionary<string, string[]>
    {
        [PlanBasic] =
        [
            "core.cadastros",
            "core.pdv",
            "core.caixa",
            "core.ordens_servico",
            "core.prescricoes",
            "core.estoque_essencial",
            "core.compras_essencial",
            "core.financeiro_operacional",
            "core.relatorios_essenciais"
        ],
        [PlanPro] =
        [
            "core.cadastros",
            "core.pdv",
            "core.caixa",
            "core.ordens_servico",
            "core.prescricoes",
            "core.estoque_essencial",
            "core.compras_essencial",
            "core.financeiro_operacional",
            "core.relatorios_essenciais",
            // Recursos Pro comprovados
            "pro.dre_gerencial",
            "pro.financeiro_forecast",
            "pro.financeiro_orcamento",
            "pro.comissoes_metas",
            "pro.crm_ia_insights",
            "pro.rede_consolidada",
            "pro.aprovacoes_alcadas"
        ]
    };

    /// <summary>
    /// Verifica se um plano possui determinado recurso.
    /// </summary>
    public static bool HasFeature(string planCode, string featureKey)
    {
        if (string.IsNullOrWhiteSpace(planCode) || string.IsNullOrWhiteSpace(featureKey)) return false;
        var code = planCode.ToUpperInvariant();
        if (PlanFeatures.TryGetValue(code, out var features))
        {
            return features.Contains(featureKey, StringComparer.OrdinalIgnoreCase);
        }
        return false;
    }
}
