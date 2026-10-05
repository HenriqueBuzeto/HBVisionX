using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Contracts;
using OticaSaas.Api.Security;
using OticaSaas.Application.Services.Purchases;

namespace OticaSaas.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/purchase-reconciliations")]
    public class PurchaseReconciliationWorkflowController : ControllerBase
    {
        private readonly IPurchaseReconciliationService _workflowService;

        public PurchaseReconciliationWorkflowController(IPurchaseReconciliationService workflowService)
        {
            _workflowService = workflowService;
        }

        private Guid GetTenantId() => TenantUserResolver.GetTenantId(User, Request.Headers);
        private Guid GetUserId() => TenantUserResolver.GetUserId(User);

        private Guid GetBranchId()
        {
            if (Request.Headers.TryGetValue("X-Branch-Id", out var val) && Guid.TryParse(val.ToString(), out var branchId))
                return branchId;
            throw new InvalidOperationException("X-Branch-Id header is missing.");
        }

        private string GetIdempotencyKey()
        {
            if (Request.Headers.TryGetValue("X-Idempotency-Key", out var val) && !string.IsNullOrWhiteSpace(val.ToString()))
                return val.ToString();
            throw new InvalidOperationException("X-Idempotency-Key header is required for this operation.");
        }

        private bool HasPermission(string permission) =>
            User.Claims.Any(c => c.Type == "permission" && c.Value == permission);

        private IActionResult HandleException(Exception ex)
        {
            // Simple mapping for now - should ideally be handled by a global exception filter
            if (ex is InvalidOperationException || ex is ArgumentException)
            {
                var code = "PURCHASE_RECONCILIATION_INVALID_STATE";
                var status = 422;

                if (ex.Message.Contains("Version", StringComparison.OrdinalIgnoreCase) || ex.Message.Contains("Concurrency conflict", StringComparison.OrdinalIgnoreCase))
                {
                    code = "PURCHASE_RECONCILIATION_VERSION_CONFLICT";
                    status = 409;
                }
                else if (ex.Message.Contains("Cannot override a structural error", StringComparison.OrdinalIgnoreCase))
                {
                    code = "DIVERGENCE_NOT_OVERRIDABLE";
                    status = 422;
                }
                else if (ex.Message.Contains("idempotency", StringComparison.OrdinalIgnoreCase) && !ex.Message.Contains("required", StringComparison.OrdinalIgnoreCase))
                {
                    code = "PURCHASE_RECONCILIATION_IDEMPOTENCY_CONFLICT";
                    status = 409;
                }
                else if (ex.Message.Contains("blocking divergences", StringComparison.OrdinalIgnoreCase))
                {
                    code = "PURCHASE_RECONCILIATION_OPEN_CRITICAL_DIVERGENCES";
                    status = 422;
                }
                else if (ex.Message.Contains("incomplete physical receipts", StringComparison.OrdinalIgnoreCase))
                {
                    code = "PURCHASE_RECONCILIATION_RECEIPT_INCOMPLETE";
                    status = 422;
                }

                return StatusCode(status, new
                {
                    type = $"https://errors.oticasaas/purchase-reconciliation/{code.ToLower().Replace('_', '-')}",
                    title = "Operation Failed",
                    status = status,
                    detail = ex.Message,
                    code = code
                });
            }

            throw ex; // Let global handler deal with 500
        }

        [HttpPost("{id:guid}/receipts")]
        public async Task<IActionResult> AttachReceipt(Guid id, [FromBody] AttachReceiptRequest request, CancellationToken cancellationToken)
        {
            if (!HasPermission("purchases.reconciliation.review")) return Forbid();

            try
            {
                var tenantId = GetTenantId();
                await _workflowService.AttachReceiptAsync(tenantId, id, request.PurchaseReceiptId, request.Version, cancellationToken);
                return NoContent();
            }
            catch (Exception ex)
            {
                return HandleException(ex);
            }
        }

        [HttpPost("{id:guid}/refresh-physical-snapshot")]
        public async Task<IActionResult> RefreshPhysicalSnapshot(Guid id, [FromBody] RefreshPhysicalSnapshotRequest request, CancellationToken cancellationToken)
        {
            if (!HasPermission("purchases.reconciliation.review")) return Forbid();

            try
            {
                var tenantId = GetTenantId();
                // Pass an empty/dummy guid for receipt since it might refresh all
                await _workflowService.RefreshPhysicalSnapshotAsync(tenantId, id, Guid.Empty, request.Version, cancellationToken);
                return NoContent();
            }
            catch (Exception ex)
            {
                return HandleException(ex);
            }
        }

        [HttpPost("{id:guid}/recalculate-divergences")]
        public async Task<IActionResult> RecalculateDivergences(Guid id, [FromBody] RecalculateDivergencesRequest request, CancellationToken cancellationToken)
        {
            if (!HasPermission("purchases.reconciliation.review")) return Forbid();

            try
            {
                var tenantId = GetTenantId();
                await _workflowService.RecalculateDivergencesAsync(tenantId, id, request.Version, cancellationToken);
                return NoContent();
            }
            catch (Exception ex)
            {
                return HandleException(ex);
            }
        }

        [HttpPost("{id:guid}/divergences/{divergenceId:guid}/resolve")]
        public async Task<IActionResult> ResolveDivergence(Guid id, Guid divergenceId, [FromBody] ResolveReconciliationDivergenceRequest request, CancellationToken cancellationToken)
        {
            if (!HasPermission("purchases.reconciliation.resolve_divergence")) return Forbid();

            try
            {
                var tenantId = GetTenantId();
                var branchId = GetBranchId();
                var userId = GetUserId();
                var idemKey = GetIdempotencyKey();

                var result = await _workflowService.ResolveDivergenceAsync(
                    tenantId, branchId, id, divergenceId, request.Version, request.ResolutionType, request.Reason, userId, idemKey, cancellationToken);
                
                return Ok(new { success = result.Success, newVersion = result.NewVersion, idempotentReplay = result.Success && result.NewVersion == request.Version });
            }
            catch (Exception ex)
            {
                return HandleException(ex);
            }
        }

        [HttpPost("{id:guid}/divergences/{divergenceId:guid}/override")]
        public async Task<IActionResult> OverrideDivergence(Guid id, Guid divergenceId, [FromBody] OverrideReconciliationDivergenceRequest request, CancellationToken cancellationToken)
        {
            if (!HasPermission("purchases.reconciliation.override_divergence")) return Forbid();

            try
            {
                var tenantId = GetTenantId();
                var branchId = GetBranchId();
                var userId = GetUserId();
                var idemKey = GetIdempotencyKey();

                if (!request.ConfirmRiskAcceptance)
                    return BadRequest(new { detail = "Risk acceptance confirmation is required." });

                var result = await _workflowService.OverrideDivergenceAsync(
                    tenantId, branchId, id, divergenceId, request.Version, request.Reason, request.Justification, userId, idemKey, cancellationToken);
                
                return Ok(new { success = result.Success, newVersion = result.NewVersion, idempotentReplay = result.Success && result.NewVersion == request.Version });
            }
            catch (Exception ex)
            {
                return HandleException(ex);
            }
        }

        [HttpPost("{id:guid}/submit-for-approval")]
        public async Task<IActionResult> SubmitForApproval(Guid id, [FromBody] SubmitPurchaseReconciliationRequest request, CancellationToken cancellationToken)
        {
            if (!HasPermission("purchases.reconciliation.submit_approval")) return Forbid();

            try
            {
                var tenantId = GetTenantId();
                var branchId = GetBranchId();
                var userId = GetUserId();
                var idemKey = GetIdempotencyKey();

                var result = await _workflowService.SubmitForApprovalAsync(
                    tenantId, branchId, id, request.Version, userId, idemKey, cancellationToken);
                
                return Ok(new { success = result.Success, newStatus = result.NewStatus, newVersion = result.NewVersion, idempotentReplay = result.Success && result.NewVersion == request.Version });
            }
            catch (Exception ex)
            {
                return HandleException(ex);
            }
        }
    }
}
