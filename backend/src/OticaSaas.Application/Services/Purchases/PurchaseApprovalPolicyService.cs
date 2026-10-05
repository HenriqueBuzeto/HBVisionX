using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases;

public sealed class PurchaseApprovalPolicyService : IPurchaseApprovalPolicyService
{
    private readonly AppDbContext _db;

    public PurchaseApprovalPolicyService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ApprovalPlan> GetApprovalPlanAsync(
        Guid tenantId,
        Guid branchId,
        decimal orderAmount,
        Guid userId,
        CancellationToken cancellationToken)
    {
        // 1. Busca todas as políticas de aprovação ativas do Tenant
        var policies = await _db.PurchaseApprovalPolicies
            .Where(p => p.TenantId == tenantId && p.IsActive)
            .ToListAsync(cancellationToken);

        // 2. Filtra as políticas aplicáveis para a faixa de valor
        var matchingPolicies = policies
            .Where(p => orderAmount >= p.MinimumAmount && orderAmount <= p.MaximumAmount)
            .ToList();

        if (!matchingPolicies.Any())
        {
            throw new InvalidOperationException("Nenhuma política de aprovação de alçada configurada para esta faixa de valores.");
        }

        // 3. Resolve precedência: Regra do Usuário > Regra de Cargo (RoleId) > Regra de Filial > Tenant Geral
        // Ordena por prioridade de especificidade e agrupa por nível de aprovação para ter o plano multinível final.
        var resolvedLevels = new List<RequiredApprovalLevel>();
        
        var levels = matchingPolicies.Select(p => p.ApprovalLevel).Distinct().OrderBy(l => l);

        foreach (var lvl in levels)
        {
            var lvlPolicies = matchingPolicies.Where(p => p.ApprovalLevel == lvl).ToList();

            // Pega a política mais específica desse nível
            var resolvedPolicy = lvlPolicies
                .OrderByDescending(p => p.UserId == userId)
                .ThenByDescending(p => p.BranchId == branchId)
                .ThenByDescending(p => p.RoleId != null)
                .First();

            resolvedLevels.Add(new RequiredApprovalLevel(
                resolvedPolicy.ApprovalLevel,
                resolvedPolicy.Sequence,
                resolvedPolicy.RoleId?.ToString(),
                resolvedPolicy.MinimumAmount,
                resolvedPolicy.MaximumAmount,
                resolvedPolicy.RequiresDistinctApprover,
                resolvedPolicy.AllowsOwnApproval
            ));
        }

        var allowsOwn = resolvedLevels.All(l => l.AllowsOwnApproval);
        var distinctReq = resolvedLevels.Any(l => l.RequiresDistinctApprover);

        return new ApprovalPlan(resolvedLevels, allowsOwn, distinctReq);
    }
}
