using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Security.Policies;

public enum PolicyResolutionStrategy
{
    Max,
    Min,
    MostRestrictive,
    MostPermissive,
    Priority
}

public sealed record PolicyDefinition(
    string PolicyKey,
    string DisplayName,
    string ValueType,
    PolicyResolutionStrategy ResolutionStrategy,
    decimal? DefaultNumericValue = null,
    string? Description = null
);

public sealed record PolicyEvaluationResult(
    bool Allowed,
    string Status, // ALLOW, DENY_POLICY_LIMIT_EXCEEDED, DENY_POLICY_NOT_CONFIGURED, APPROVAL_REQUIRED
    decimal? ResolvedLimit,
    decimal? RequestedValue,
    string Source, // USER_OVERRIDE, GROUP, TENANT_DEFAULT, NOT_CONFIGURED
    string? Reason = null
);

public interface IPolicyEngine
{
    Task<decimal?> ResolveNumericPolicyLimitAsync(Guid tenantId, Guid userId, string policyKey, CancellationToken cancellationToken = default);
    Task<PolicyEvaluationResult> EvaluateSalesDiscountAsync(Guid tenantId, Guid userId, decimal requestedDiscountPercent, bool hasDiscountApplyPerm, bool hasDiscountOverridePerm, CancellationToken cancellationToken = default);
    Task<PolicyEvaluationResult> EvaluatePurchaseApprovalAsync(Guid tenantId, Guid userId, decimal orderAmount, bool hasApprovePerm, CancellationToken cancellationToken = default);
    Task<PolicyEvaluationResult> EvaluateCashWithdrawalAsync(Guid tenantId, Guid userId, decimal requestedAmount, bool hasWithdrawPerm, CancellationToken cancellationToken = default);
    Task<PolicyEvaluationResult> EvaluateCreditLimitGrantAsync(Guid tenantId, Guid userId, decimal currentCreditLimit, decimal requestedCreditLimit, bool hasCreditLimitEditPerm, CancellationToken cancellationToken = default);
    Task<PolicyEvaluationResult> EvaluateReceivableDiscountAsync(Guid tenantId, Guid userId, decimal discountAmount, decimal totalAmount, bool hasSettlePerm, CancellationToken cancellationToken = default);
}

public sealed class PolicyEngine : IPolicyEngine
{
    private readonly AppDbContext _db;
    private readonly ILogger<PolicyEngine> _logger;

    public static readonly IReadOnlyDictionary<string, PolicyDefinition> Definitions = new Dictionary<string, PolicyDefinition>(StringComparer.OrdinalIgnoreCase)
    {
        ["sales.discount.max_percent"] = new("sales.discount.max_percent", "Desconto Máximo em Venda (%)", "Numeric", PolicyResolutionStrategy.Max, null, "Percentual máximo de desconto manual permitido no PDV"),
        ["purchases.approval.max_amount"] = new("purchases.approval.max_amount", "Alçada de Aprovação de Compras (R$)", "Numeric", PolicyResolutionStrategy.Max, null, "Valor monetário máximo que o operador pode aprovar"),
        ["cash.withdraw.max_amount"] = new("cash.withdraw.max_amount", "Limite Máximo de Sangria (R$)", "Numeric", PolicyResolutionStrategy.Max, null, "Valor máximo por movimentação de sangria"),
        ["customers.credit_limit.max_grant"] = new("customers.credit_limit.max_grant", "Teto de Limite de Crédito Próprio (R$)", "Numeric", PolicyResolutionStrategy.Max, null, "Valor máximo absoluto ou de incremento ao conceder limite a clientes"),
        ["finance.discount.max_percent"] = new("finance.discount.max_percent", "Desconto Máximo na Baixa de Título (%)", "Numeric", PolicyResolutionStrategy.Max, null, "Percentual máximo de desconto permitido ao baixar recebíveis")
    };

    public PolicyEngine(AppDbContext db, ILogger<PolicyEngine> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<decimal?> ResolveNumericPolicyLimitAsync(Guid tenantId, Guid userId, string policyKey, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == userId && u.DeletedAt == null, cancellationToken);

        if (user == null || user.Status != "active") return null;

        // Tenant Director tem autoridade ilimitada institucional dentro do seu tenant
        if (user.IsTenantDirector)
        {
            return decimal.MaxValue;
        }

        // 1. User Policy Override (Precedência máxima individual)
        // Busca na tabela de overrides do usuário para a permissão associada à policy
        var userOverride = await _db.UserPermissionOverrides
            .AsNoTracking()
            .Include(o => o.Permission)
            .FirstOrDefaultAsync(o => o.TenantId == tenantId && o.UserId == userId && o.Permission.PolicyKey == policyKey, cancellationToken);

        if (userOverride?.LimitValue != null)
        {
            return userOverride.LimitValue;
        }

        // 2. Group Policy Values com ResolutionStrategy
        var userProfileIds = await _db.UserProfiles
            .AsNoTracking()
            .Where(up => up.TenantId == tenantId && up.UserId == userId)
            .Select(up => up.ProfileId)
            .ToListAsync(cancellationToken);

        if (userProfileIds.Count > 0)
        {
            var groupLimits = await _db.ProfilePermissions
                .AsNoTracking()
                .Include(pp => pp.Permission)
                .Where(pp => pp.TenantId == tenantId && userProfileIds.Contains(pp.ProfileId) && pp.Permission.PolicyKey == policyKey && pp.LimitValue != null)
                .Select(pp => pp.LimitValue!.Value)
                .ToListAsync(cancellationToken);

            if (groupLimits.Count > 0)
            {
                var definition = Definitions.TryGetValue(policyKey, out var def) ? def : null;
                var strategy = definition?.ResolutionStrategy ?? PolicyResolutionStrategy.Max;

                return strategy switch
                {
                    PolicyResolutionStrategy.Min or PolicyResolutionStrategy.MostRestrictive => groupLimits.Min(),
                    PolicyResolutionStrategy.Max or PolicyResolutionStrategy.MostPermissive => groupLimits.Max(),
                    _ => groupLimits.First()
                };
            }
        }

        // 3. Tenant Default
        if (Definitions.TryGetValue(policyKey, out var tenantDef) && tenantDef.DefaultNumericValue.HasValue)
        {
            return tenantDef.DefaultNumericValue.Value;
        }

        // 4. NOT_CONFIGURED (Distinto de 0)
        return null;
    }

    public async Task<PolicyEvaluationResult> EvaluateSalesDiscountAsync(
        Guid tenantId,
        Guid userId,
        decimal requestedDiscountPercent,
        bool hasDiscountApplyPerm,
        bool hasDiscountOverridePerm,
        CancellationToken cancellationToken = default)
    {
        if (!hasDiscountApplyPerm)
        {
            return new PolicyEvaluationResult(false, "DENY_NO_PERMISSION", null, requestedDiscountPercent, "PERMISSION", "Operador não possui permissão de aplicar desconto (sales.discount.apply).");
        }

        if (requestedDiscountPercent <= 0)
        {
            return new PolicyEvaluationResult(true, "ALLOW", null, requestedDiscountPercent, "ZERO_DISCOUNT", "Venda sem desconto manual.");
        }

        var limit = await ResolveNumericPolicyLimitAsync(tenantId, userId, "sales.discount.max_percent", cancellationToken);

        if (limit == null)
        {
            // NOT_CONFIGURED: Se o operador possui sales.discount.override, permite; caso contrário exige configuração ou aprovação
            if (hasDiscountOverridePerm)
            {
                return new PolicyEvaluationResult(true, "ALLOW", null, requestedDiscountPercent, "DISCOUNT_OVERRIDE", "Desconto liberado por override gerencial.");
            }

            return new PolicyEvaluationResult(false, "DENY_POLICY_NOT_CONFIGURED", null, requestedDiscountPercent, "NOT_CONFIGURED", "Política de desconto não configurada no grupo do vendedor.");
        }

        if (requestedDiscountPercent <= limit.Value)
        {
            return new PolicyEvaluationResult(true, "ALLOW", limit.Value, requestedDiscountPercent, "POLICY_LIMIT", "Desconto dentro da alçada permitida.");
        }

        if (hasDiscountOverridePerm)
        {
            return new PolicyEvaluationResult(true, "ALLOW", limit.Value, requestedDiscountPercent, "DISCOUNT_OVERRIDE", $"Desconto ({requestedDiscountPercent}%) excede limite ({limit.Value}%), mas autorizado por sales.discount.override.");
        }

        return new PolicyEvaluationResult(false, "DENY_POLICY_LIMIT_EXCEEDED", limit.Value, requestedDiscountPercent, "POLICY_LIMIT", $"Desconto solicitado ({requestedDiscountPercent}%) excede o limite permitido ({limit.Value}%).");
    }

    public async Task<PolicyEvaluationResult> EvaluatePurchaseApprovalAsync(
        Guid tenantId,
        Guid userId,
        decimal orderAmount,
        bool hasApprovePerm,
        CancellationToken cancellationToken = default)
    {
        if (!hasApprovePerm)
        {
            return new PolicyEvaluationResult(false, "DENY_NO_PERMISSION", null, orderAmount, "PERMISSION", "Operador não possui permissão de aprovar compras (purchases.approve).");
        }

        var limit = await ResolveNumericPolicyLimitAsync(tenantId, userId, "purchases.approval.max_amount", cancellationToken);

        if (limit == null)
        {
            return new PolicyEvaluationResult(false, "DENY_POLICY_NOT_CONFIGURED", null, orderAmount, "NOT_CONFIGURED", "Alçada de compras não configurada.");
        }

        if (orderAmount <= limit.Value)
        {
            return new PolicyEvaluationResult(true, "ALLOW", limit.Value, orderAmount, "POLICY_LIMIT", "Pedido de compras aprovado dentro da alçada.");
        }

        return new PolicyEvaluationResult(false, "DENY_POLICY_LIMIT_EXCEEDED", limit.Value, orderAmount, "POLICY_LIMIT", $"Valor do pedido de compra (R$ {orderAmount:N2}) excede a alçada permitida (R$ {limit.Value:N2}).");
    }

    public async Task<PolicyEvaluationResult> EvaluateCashWithdrawalAsync(
        Guid tenantId,
        Guid userId,
        decimal requestedAmount,
        bool hasWithdrawPerm,
        CancellationToken cancellationToken = default)
    {
        if (!hasWithdrawPerm)
        {
            return new PolicyEvaluationResult(false, "DENY_NO_PERMISSION", null, requestedAmount, "PERMISSION", "Operador não possui permissão de sangria (cash.withdraw.create).");
        }

        if (requestedAmount <= 0)
        {
            return new PolicyEvaluationResult(false, "DENY_INVALID_VALUE", null, requestedAmount, "VALIDATION", "Valor da sangria deve ser positivo.");
        }

        var limit = await ResolveNumericPolicyLimitAsync(tenantId, userId, "cash.withdraw.max_amount", cancellationToken);

        if (limit == null)
        {
            return new PolicyEvaluationResult(false, "DENY_POLICY_NOT_CONFIGURED", null, requestedAmount, "NOT_CONFIGURED", "Limite de sangria não configurado.");
        }

        if (requestedAmount <= limit.Value)
        {
            return new PolicyEvaluationResult(true, "ALLOW", limit.Value, requestedAmount, "POLICY_LIMIT", "Sangria dentro do limite permitido.");
        }

        return new PolicyEvaluationResult(false, "DENY_POLICY_LIMIT_EXCEEDED", limit.Value, requestedAmount, "POLICY_LIMIT", $"Valor da sangria (R$ {requestedAmount:N2}) excede o limite máximo permitido por operação (R$ {limit.Value:N2}).");
    }

    public async Task<PolicyEvaluationResult> EvaluateCreditLimitGrantAsync(
        Guid tenantId,
        Guid userId,
        decimal currentCreditLimit,
        decimal requestedCreditLimit,
        bool hasCreditLimitEditPerm,
        CancellationToken cancellationToken = default)
    {
        if (!hasCreditLimitEditPerm)
        {
            return new PolicyEvaluationResult(false, "DENY_NO_PERMISSION", null, requestedCreditLimit, "PERMISSION", "Operador não possui permissão de alterar limite de crédito (customers.credit_limit.edit).");
        }

        // Semântica Formal: max_grant representa o TETO MÁXIMO ABSOLUTO que o operador pode conceder a um cliente
        var maxGrantLimit = await ResolveNumericPolicyLimitAsync(tenantId, userId, "customers.credit_limit.max_grant", cancellationToken);

        if (maxGrantLimit == null)
        {
            return new PolicyEvaluationResult(false, "DENY_POLICY_NOT_CONFIGURED", null, requestedCreditLimit, "NOT_CONFIGURED", "Teto de concessão de limite de crédito não configurado.");
        }

        if (requestedCreditLimit <= maxGrantLimit.Value)
        {
            return new PolicyEvaluationResult(true, "ALLOW", maxGrantLimit.Value, requestedCreditLimit, "POLICY_LIMIT", $"Limite de crédito (R$ {requestedCreditLimit:N2}) dentro do teto de alçada do operador (R$ {maxGrantLimit.Value:N2}).");
        }

        return new PolicyEvaluationResult(false, "DENY_POLICY_LIMIT_EXCEEDED", maxGrantLimit.Value, requestedCreditLimit, "POLICY_LIMIT", $"Limite de crédito solicitado (R$ {requestedCreditLimit:N2}) excede o teto máximo de concessão do operador (R$ {maxGrantLimit.Value:N2}).");
    }

    public async Task<PolicyEvaluationResult> EvaluateReceivableDiscountAsync(
        Guid tenantId,
        Guid userId,
        decimal discountAmount,
        decimal totalAmount,
        bool hasSettlePerm,
        CancellationToken cancellationToken = default)
    {
        if (!hasSettlePerm)
        {
            return new PolicyEvaluationResult(false, "DENY_NO_PERMISSION", null, discountAmount, "PERMISSION", "Operador não possui permissão para baixar recebíveis (finance.receivables.settle).");
        }

        // Baixa simples sem desconto -> Liberada diretamente
        if (discountAmount <= 0 || totalAmount <= 0)
        {
            return new PolicyEvaluationResult(true, "ALLOW", null, 0m, "NO_DISCOUNT", "Baixa de título integral sem desconto.");
        }

        var discountPercent = (discountAmount / totalAmount) * 100m;
        var limit = await ResolveNumericPolicyLimitAsync(tenantId, userId, "finance.discount.max_percent", cancellationToken);

        if (limit == null)
        {
            return new PolicyEvaluationResult(false, "DENY_POLICY_NOT_CONFIGURED", null, discountPercent, "NOT_CONFIGURED", "Política de desconto em baixas financeiras não configurada.");
        }

        if (discountPercent <= limit.Value)
        {
            return new PolicyEvaluationResult(true, "ALLOW", limit.Value, discountPercent, "POLICY_LIMIT", $"Desconto na liquidação ({discountPercent:N2}%) dentro do limite permitido ({limit.Value}%).");
        }

        return new PolicyEvaluationResult(false, "DENY_POLICY_LIMIT_EXCEEDED", limit.Value, discountPercent, "POLICY_LIMIT", $"Desconto de liquidação ({discountPercent:N2}%) excede o limite máximo permitido ({limit.Value}%).");
    }
}
