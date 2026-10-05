using System;
using System.Threading;
using System.Threading.Tasks;

using OticaSaas.Application.Services.Purchases.Models;

namespace OticaSaas.Application.Services.Purchases
{
    public interface IPurchaseReconciliationService
    {
        Task<GetOrCreateReconciliationResult> GetOrCreateFromPreparedReceiptAsync(
            Guid tenantId,
            Guid branchId,
            Guid supplierInvoiceId,
            Guid purchaseReceiptId,
            string idempotencyKey,
            CancellationToken cancellationToken);

        Task AttachReceiptAsync(
            Guid tenantId,
            Guid reconciliationId,
            Guid purchaseReceiptId,
            long expectedVersion,
            CancellationToken cancellationToken);

        Task ApplyCostAllocationAsync(
            Guid tenantId,
            Guid reconciliationId,
            string costType,
            string allocationMethod,
            decimal sourceAmount,
            long expectedVersion,
            System.Collections.Generic.List<Features.Purchases.Reconciliations.Commands.ManualAllocationDto>? manualAllocations,
            CancellationToken cancellationToken);

        Task RecalculateCostCompositionAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedVersion,
            CancellationToken cancellationToken);

        Task ConfirmCostCompositionAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedVersion,
            string costCompositionHash,
            string idempotencyKey,
            Guid userId,
            CancellationToken cancellationToken);

        Task RefreshPhysicalSnapshotAsync(
            Guid tenantId,
            Guid reconciliationId,
            Guid purchaseReceiptId,
            long expectedVersion,
            CancellationToken cancellationToken);

        Task RecalculateDivergencesAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedVersion,
            CancellationToken cancellationToken);

        Task<ResolveDivergenceResult> ResolveDivergenceAsync(
            Guid tenantId,
            Guid branchId,
            Guid reconciliationId,
            Guid divergenceId,
            long expectedVersion,
            string resolutionType,
            string reason,
            Guid userId,
            string idempotencyKey,
            CancellationToken cancellationToken);

        Task<OverrideDivergenceResult> OverrideDivergenceAsync(
            Guid tenantId,
            Guid branchId,
            Guid reconciliationId,
            Guid divergenceId,
            long expectedVersion,
            string Reason,
            string justification,
            Guid userId,
            string idempotencyKey,
            CancellationToken cancellationToken);

        Task<SubmitForApprovalResult> SubmitForApprovalAsync(
            Guid tenantId,
            Guid branchId,
            Guid reconciliationId,
            long expectedVersion,
            Guid userId,
            string idempotencyKey,
            CancellationToken cancellationToken);
    }
}
