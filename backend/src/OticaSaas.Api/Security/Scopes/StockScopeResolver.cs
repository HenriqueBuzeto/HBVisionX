using System;
using System.Linq.Expressions;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Api.Security.Scopes;

public sealed class StockScopeResolver : IDataScopeResolver<StockBalance>
{
    private readonly IBranchAccessService _branchAccessService;

    public StockScopeResolver(IBranchAccessService branchAccessService)
    {
        _branchAccessService = branchAccessService;
    }

    public async Task<Expression<Func<StockBalance, bool>>> BuildScopeFilterAsync(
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
                return item => item.TenantId == tenantId && allowedBranches.Contains(item.BranchId) && item.BranchId == branchId;
            case DataScopeType.MultiBranch:
            case DataScopeType.Tenant:
                return item => item.TenantId == tenantId && allowedBranches.Contains(item.BranchId);
            default:
                return item => false;
        }
    }

    public async Task<(bool Allowed, string? Reason)> ValidateTransferScopeAsync(
        Guid tenantId,
        Guid userId,
        Guid sourceBranchId,
        Guid destinationBranchId,
        CancellationToken cancellationToken = default)
    {
        var canAccessSource = await _branchAccessService.IsBranchAllowedAsync(tenantId, userId, sourceBranchId, cancellationToken);
        if (!canAccessSource)
        {
            return (false, "Operador não possui acesso à filial de origem da transferência.");
        }

        var destinationAllowed = await _branchAccessService.IsBranchAllowedAsync(tenantId, userId, destinationBranchId, cancellationToken);
        if (!destinationAllowed)
        {
            return (false, "Operador não possui acesso à filial de destino da transferência.");
        }

        return (true, null);
    }
}
