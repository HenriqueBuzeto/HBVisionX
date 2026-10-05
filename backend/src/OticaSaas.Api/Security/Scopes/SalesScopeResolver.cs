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
        switch (requestedScope)
        {
            case DataScopeType.Own:
                // Restrito às vendas criadas ou associadas ao vendedor
                return s => s.TenantId == tenantId && s.CreatedBy == userId;

            case DataScopeType.Branch:
                // Restrito à filial selecionada
                var effectiveBranchId = currentBranchId ?? Guid.Empty;
                return s => s.TenantId == tenantId && s.BranchId == effectiveBranchId;

            case DataScopeType.MultiBranch:
                // Restrito ao conjunto de filiais autorizadas
                var allowedBranches = await _branchAccessService.GetAllowedBranchIdsAsync(tenantId, userId, cancellationToken);
                return s => s.TenantId == tenantId && allowedBranches.Contains(s.BranchId);

            case DataScopeType.Tenant:
            default:
                // Todo o tenant (fronteira estrita de isolamento multi-tenant)
                return s => s.TenantId == tenantId;
        }
    }
}
