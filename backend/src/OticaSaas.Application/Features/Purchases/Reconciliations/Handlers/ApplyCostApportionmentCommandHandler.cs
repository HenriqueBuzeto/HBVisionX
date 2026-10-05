using OticaSaas.Application.Common;
using OticaSaas.Application.Features.Purchases.Reconciliations.Commands;
using OticaSaas.Application.Services.Purchases;
using System.Threading;
using System.Threading.Tasks;
using System;

namespace OticaSaas.Application.Features.Purchases.Reconciliations.Handlers
{
    public class ApplyCostApportionmentCommandHandler : ICommandHandler<ApplyCostApportionmentCommand, Result>
    {
        private readonly IPurchaseReconciliationService _purchaseReconciliationService;
        private readonly ICurrentTenant _currentTenant;

        public ApplyCostApportionmentCommandHandler(
            IPurchaseReconciliationService purchaseReconciliationService,
            ICurrentTenant currentTenant)
        {
            _purchaseReconciliationService = purchaseReconciliationService;
            _currentTenant = currentTenant;
        }

        public async Task<Result> Handle(ApplyCostApportionmentCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var tenantId = _currentTenant.TenantId;
                if (!tenantId.HasValue)
                    return Result.Failure("Tenant is required");

                await _purchaseReconciliationService.ApplyCostAllocationAsync(
                    tenantId.Value,
                    request.ReconciliationId,
                    request.CostType,
                    request.AllocationMethod,
                    request.SourceAmount,
                    request.ExpectedVersion,
                    request.ManualAllocations,
                    cancellationToken);

                return Result.Success();
            }
            catch (Exception ex)
            {
                return Result.Failure(ex.Message);
            }
        }
    }
}
