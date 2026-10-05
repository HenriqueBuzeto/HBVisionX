using System;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Security.Scopes;

public sealed class WorkOrderScopeResolver
{
    private readonly AppDbContext _db;
    private readonly IBranchAccessService _branchAccessService;

    public WorkOrderScopeResolver(AppDbContext db, IBranchAccessService branchAccessService)
    {
        _db = db;
        _branchAccessService = branchAccessService;
    }

    public async Task<Expression<Func<OpticalServiceOrder, bool>>> BuildScopeFilterAsync(
        Guid tenantId,
        Guid userId,
        Guid? currentBranchId,
        DataScopeType requestedScope,
        CancellationToken cancellationToken = default)
    {
        switch (requestedScope)
        {
            case DataScopeType.Branch:
                var branchId = currentBranchId ?? Guid.Empty;
                return os => os.TenantId == tenantId && os.BranchId == branchId;

            case DataScopeType.MultiBranch:
                var allowedBranches = await _branchAccessService.GetAllowedBranchIdsAsync(tenantId, userId, cancellationToken);
                return os => os.TenantId == tenantId && allowedBranches.Contains(os.BranchId);

            case DataScopeType.Tenant:
            default:
                return os => os.TenantId == tenantId;
        }
    }

    public async Task<(bool Allowed, string? Reason)> ValidateAccessByIdAsync(
        Guid tenantId,
        Guid userId,
        Guid workOrderId,
        CancellationToken cancellationToken = default)
    {
        var os = await _db.OpticalServiceOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == workOrderId, cancellationToken);

        if (os == null)
        {
            return (false, "Ordem de Serviço não encontrada.");
        }

        var isBranchAllowed = await _branchAccessService.IsBranchAllowedAsync(tenantId, userId, os.BranchId, cancellationToken);
        if (!isBranchAllowed)
        {
            return (false, "Cross-Branch IDOR Bloqueado: Operador não possui acesso à filial proprietária desta Ordem de Serviço.");
        }

        return (true, null);
    }
}
