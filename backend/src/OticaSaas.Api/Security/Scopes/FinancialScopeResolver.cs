using System;
using System.Linq.Expressions;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Api.Security.Scopes;

public sealed class FinancialScopeResolver
{
    private readonly IBranchAccessService _branchAccessService;

    public FinancialScopeResolver(IBranchAccessService branchAccessService)
    {
        _branchAccessService = branchAccessService;
    }

    public async Task<Expression<Func<FinancialReceivable, bool>>> BuildReceivablesFilterAsync(
        Guid tenantId,
        Guid userId,
        Guid? currentBranchId,
        DataScopeType requestedScope,
        CancellationToken cancellationToken = default)
    {
        var allowedBranches = await _branchAccessService.GetAllowedBranchIdsAsync(tenantId, userId, cancellationToken);
        switch (requestedScope)
        {
            case DataScopeType.Branch:
                var branchId = currentBranchId ?? Guid.Empty;
                return r => r.TenantId == tenantId && allowedBranches.Contains(r.BranchId) && r.BranchId == branchId;
            case DataScopeType.MultiBranch:
            case DataScopeType.Tenant:
                return r => r.TenantId == tenantId && allowedBranches.Contains(r.BranchId);
            default:
                return r => false;
        }
    }

    public Expression<Func<CashSession, bool>> BuildCashSessionFilter(Guid tenantId, Guid? currentBranchId)
    {
        var branchId = currentBranchId ?? Guid.Empty;
        return cs => cs.TenantId == tenantId && cs.BranchId == branchId;
    }
}
