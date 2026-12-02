using System;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Api.Security.Scopes;

public sealed class SalesScopeResolver : IDataScopeResolver<Sale>
{
    private readonly IBranchAccessService _branchAccessService;

    public SalesScopeResolver(IBranchAccessService branchAccessService)
    {
        _branchAccessService = branchAccessService;
    }

    public async Task<Expression<Func<Sale, bool>>> BuildScopeFilterAsync(
        Guid tenantId,
        Guid userId,
        Guid? currentBranchId,
        DataScopeType requestedScope,
        CancellationToken cancellationToken = default)
    {
        var allowedBranches = await _branchAccessService.GetAllowedBranchIdsAsync(tenantId, userId, cancellationToken);
        switch (requestedScope)
        {
            case DataScopeType.Own:
                return s => s.TenantId == tenantId && allowedBranches.Contains(s.BranchId) && s.CreatedBy == userId;
            case DataScopeType.Branch:
                var branch = currentBranchId ?? Guid.Empty;
                return s => s.TenantId == tenantId && allowedBranches.Contains(s.BranchId) && s.BranchId == branch;
            case DataScopeType.MultiBranch:
            case DataScopeType.Tenant:
                // A requested scope must never expand the user's authorized branch set.
                return s => s.TenantId == tenantId && allowedBranches.Contains(s.BranchId);
            default:
                return s => false;
        }
    }
}
