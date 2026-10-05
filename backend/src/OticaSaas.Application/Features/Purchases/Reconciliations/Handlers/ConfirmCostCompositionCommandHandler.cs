using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Features.Purchases.Reconciliations.Commands;
using OticaSaas.Application.Services.Purchases;

namespace OticaSaas.Application.Features.Purchases.Reconciliations.Handlers
{
    public class ConfirmCostCompositionCommandHandler : ICommandHandler<ConfirmCostCompositionCommand, Result>
    {
        private readonly IPurchaseReconciliationService _purchaseReconciliationService;
        private readonly ICurrentTenant _currentTenant;
        private readonly ICurrentUser _currentUser;
        private readonly ILogger<ConfirmCostCompositionCommandHandler> _logger;

        public ConfirmCostCompositionCommandHandler(
            IPurchaseReconciliationService purchaseReconciliationService,
            ICurrentTenant currentTenant,
            ICurrentUser currentUser,
            ILogger<ConfirmCostCompositionCommandHandler> logger)
        {
            _purchaseReconciliationService = purchaseReconciliationService;
            _currentTenant = currentTenant;
            _currentUser = currentUser;
            _logger = logger;
        }

        public async Task<Result> Handle(ConfirmCostCompositionCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var tenantId = _currentTenant.TenantId;
                if (!tenantId.HasValue) return Result.Failure("Tenant is required");

                var userId = _currentUser.UserId;
                if (!userId.HasValue) return Result.Failure("User is required");

                await _purchaseReconciliationService.ConfirmCostCompositionAsync(
                    tenantId: tenantId.Value,
                    reconciliationId: request.ReconciliationId,
                    expectedVersion: request.ExpectedVersion,
                    costCompositionHash: request.CostCompositionHash,
                    idempotencyKey: request.IdempotencyKey,
                    userId: userId.Value,
                    cancellationToken: cancellationToken);

                return Result.Success();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Failed to confirm cost composition: {Message}", ex.Message);
                return Result.Failure(ex.Message);
            }
        }
    }
}
