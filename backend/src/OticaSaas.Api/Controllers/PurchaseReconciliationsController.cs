using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Application.Services.Purchases;

namespace OticaSaas.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/purchase-reconciliations")]
    public class PurchaseReconciliationsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly OticaSaas.Application.Common.ICommandDispatcher _commandDispatcher;

        public PurchaseReconciliationsController(AppDbContext db, OticaSaas.Application.Common.ICommandDispatcher commandDispatcher)
        {
            _db = db;
            _commandDispatcher = commandDispatcher;
        }

        [HttpGet]
        public async Task<IActionResult> GetList(
            [FromQuery] Guid? branchId,
            [FromQuery] string? status,
            [FromQuery] Guid? supplierId,
            [FromQuery] Guid? purchaseOrderId,
            [FromQuery] Guid? supplierInvoiceId,
            [FromQuery] Guid? purchaseReceiptId,
            [FromQuery] string? search,
            [FromQuery] bool? hasDivergences,
            [FromQuery] DateTimeOffset? createdFrom,
            [FromQuery] DateTimeOffset? createdTo,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
            
            bool hasCorporateView = User.HasClaim(c => (c.Type == "Permission" || c.Type == "permission") && c.Value == "purchases.reconciliation.view_all_branches");

            var query = _db.PurchaseReconciliations
                .AsNoTracking()
                .Where(r => r.TenantId == tenantId);

            if (branchId.HasValue)
            {
                // In a full implementation, check if the user has access to this specific branch
                query = query.Where(r => r.BranchId == branchId.Value);
            }
            else
            {
                if (!hasCorporateView)
                {
                    return Forbid();
                }
            }

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(r => r.Status == status);

            if (supplierId.HasValue)
                query = query.Where(r => r.SupplierId == supplierId.Value);

            if (supplierInvoiceId.HasValue)
                query = query.Where(r => r.SupplierInvoiceId == supplierInvoiceId.Value);

            if (purchaseOrderId.HasValue)
                query = query.Where(r => r.PurchaseOrders.Any(po => po.PurchaseOrderId == purchaseOrderId.Value));

            if (purchaseReceiptId.HasValue)
                query = query.Where(r => r.Receipts.Any(pr => pr.PurchaseReceiptId == purchaseReceiptId.Value));

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(r => r.Number.Contains(search));

            if (hasDivergences.HasValue && hasDivergences.Value)
                query = query.Where(r => r.Divergences.Any(d => d.Status == "OPEN"));

            if (createdFrom.HasValue)
                query = query.Where(r => r.CreatedAt >= createdFrom.Value);

            if (createdTo.HasValue)
                query = query.Where(r => r.CreatedAt <= createdTo.Value);

            // Ensure safe pagination
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(r => r.UpdatedAt)
                .ThenByDescending(r => r.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new
                {
                    r.Id,
                    r.BranchId,
                    r.SupplierId,
                    r.SupplierInvoiceId,
                    r.Number,
                    r.Status,
                    r.TotalRecognizedAmount,
                    r.CreatedAt,
                    r.UpdatedAt,
                    HasOpenDivergences = r.Divergences.Any(d => d.Status == "OPEN")
                })
                .ToListAsync(cancellationToken);

            return Ok(new
            {
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                Items = items
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

            var reconciliation = await _db.PurchaseReconciliations
                .AsNoTracking()
                .Include(r => r.Items)
                .Include(r => r.Divergences)
                .Include(r => r.Receipts)
                .Include(r => r.PurchaseOrders)
                .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId, cancellationToken);

            if (reconciliation == null) return NotFound();

            var result = new
            {
                reconciliation.Id,
                reconciliation.BranchId,
                reconciliation.SupplierId,
                reconciliation.SupplierInvoiceId,
                reconciliation.Number,
                reconciliation.Status,
                reconciliation.Version,
                reconciliation.ReconciliationCycle,
                reconciliation.PrimaryPurchaseOrderId,
                reconciliation.TotalRecognizedAmount,
                reconciliation.InvoiceFreightAmount,
                reconciliation.RecognizedFreightAmount,
                reconciliation.InvoiceInsuranceAmount,
                reconciliation.RecognizedInsuranceAmount,
                reconciliation.InvoiceOtherExpensesAmount,
                reconciliation.RecognizedOtherExpensesAmount,
                reconciliation.InvoiceDiscountAmount,
                reconciliation.RecognizedDiscountAmount,
                reconciliation.RecognizedBonusAmount,
                reconciliation.FinalAcquisitionCost,
                reconciliation.CreatedAt,
                reconciliation.UpdatedAt,
                Items = reconciliation.Items.Select(i => new { i.Id, i.ProductId, i.ProductVariantId, i.InvoicedQuantity, i.ReceivedQuantity, i.RecognizedQuantity, i.InvoicedUnitPrice, i.FinalUnitCost }),
                Divergences = reconciliation.Divergences.Select(d => new { d.Id, d.Code, d.Category, d.Severity, d.Status }),
                Receipts = reconciliation.Receipts.Select(r => new { r.Id, r.PurchaseReceiptId }),
                PurchaseOrders = reconciliation.PurchaseOrders.Select(p => new { p.Id, p.PurchaseOrderId, p.IsPrimary })
            };

            return Ok(result);
        }

        [HttpGet("dashboard-metrics")]
        public async Task<IActionResult> GetDashboardMetrics([FromQuery] Guid? branchId, CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
            bool hasCorporateView = User.HasClaim(c => c.Type == "Permission" && c.Value == "purchases.reconciliation.view_all_branches");

            var query = _db.PurchaseReconciliations
                .AsNoTracking()
                .Where(r => r.TenantId == tenantId);

            if (branchId.HasValue)
            {
                query = query.Where(r => r.BranchId == branchId.Value);
            }
            else if (!hasCorporateView)
            {
                return Forbid();
            }

            // Dashboard is typically for active processes in the last 30 days
            var thirtyDaysAgo = DateTimeOffset.UtcNow.AddDays(-30);
            query = query.Where(r => r.CreatedAt >= thirtyDaysAgo);

            var metrics = await query
                .GroupBy(r => 1)
                .Select(g => new
                {
                    AwaitingReceipt = g.Count(r => r.Status == "PENDING_PHYSICAL_RECEIPT"),
                    AwaitingReview = g.Count(r => r.Status == "PENDING_COMMERCIAL_REVIEW"),
                    WithDivergences = g.Count(r => r.Status == "DIVERGENT"),
                    AwaitingApproval = g.Count(r => r.Status == "PENDING_APPROVAL"),
                    ReadyToPost = g.Count(r => r.Status == "READY_TO_POST"),
                    TotalPendingValue = g.Where(r => r.Status != "POSTED" && r.Status != "REVERSED" && r.Status != "CANCELED")
                                         .Sum(r => r.TotalRecognizedAmount)
                })
                .FirstOrDefaultAsync(cancellationToken);

            return Ok(metrics ?? new
            {
                AwaitingReceipt = 0,
                AwaitingReview = 0,
                WithDivergences = 0,
                AwaitingApproval = 0,
                ReadyToPost = 0,
                TotalPendingValue = 0m
            });
        }

        [HttpGet("{id}/items")]
        public async Task<IActionResult> GetItems(Guid id, CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

            var items = await _db.PurchaseReconciliationItems
                .AsNoTracking()
                .Include(i => i.Receipts)
                .Where(i => i.PurchaseReconciliationId == id && i.TenantId == tenantId)
                .OrderBy(i => i.CreatedAt)
                .ToListAsync(cancellationToken);

            return Ok(items);
        }

        [HttpPost("{id}/post")]
        public async Task<IActionResult> PostReconciliation(
            Guid id,
            [FromBody] PostReconciliationRequest request,
            [FromServices] IPurchaseEfectivationService efectivationService,
            CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
            var userId = TenantUserResolver.GetUserId(User);

            await efectivationService.PostReconciliationAsync(
                tenantId: tenantId,
                reconciliationId: id,
                expectedVersion: request.ExpectedVersion,
                userId: userId,
                idempotencyKey: request.IdempotencyKey,
                cancellationToken: cancellationToken);

            return Ok(new { Success = true });
        }

        [HttpPost("{id}/reverse")]
        public async Task<IActionResult> ReverseReconciliation(
            Guid id,
            [FromBody] ReverseReconciliationRequest request,
            [FromServices] IPurchaseEfectivationService efectivationService,
            CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
            var userId = TenantUserResolver.GetUserId(User);

            await efectivationService.ReverseReconciliationAsync(
                tenantId: tenantId,
                reconciliationId: id,
                expectedVersion: request.ExpectedVersion,
                reason: request.Reason,
                userId: userId,
                cancellationToken: cancellationToken);

            return Ok(new { Success = true });
        }

        public class PostReconciliationRequest
        {
            public long ExpectedVersion { get; set; }
            public string IdempotencyKey { get; set; } = null!;
        }

        public class ReverseReconciliationRequest
        {
            public long ExpectedVersion { get; set; }
            public string Reason { get; set; } = null!;
        }

        [HttpGet("{id}/divergences")]
        public async Task<IActionResult> GetDivergences(Guid id, CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

            var divergences = await _db.PurchaseReconciliationDivergences
                .AsNoTracking()
                .Where(d => d.PurchaseReconciliationId == id && d.TenantId == tenantId)
                .OrderByDescending(d => d.DetectedAt)
                .ToListAsync(cancellationToken);

            return Ok(divergences);
        }

        [HttpGet("{id}/history")]
        public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

            bool hasAuditView = User.HasClaim(c => (c.Type == "Permission" || c.Type == "permission") && c.Value == "purchases.reconciliation.view_audit");
            if (!hasAuditView)
            {
                return Forbid();
            }

            var history = await _db.PurchaseReconciliationHistory
                .AsNoTracking()
                .Where(h => h.PurchaseReconciliationId == id && h.TenantId == tenantId)
                .OrderByDescending(h => h.PerformedAt)
                .ToListAsync(cancellationToken);

            return Ok(history);
        }

        [HttpPost("{id}/cost-composition/apply")]
        public async Task<IActionResult> ApplyCostApportionment(Guid id, [FromBody] OticaSaas.Application.Features.Purchases.Reconciliations.Commands.ApplyCostApportionmentCommand command)
        {
            if (id != command.ReconciliationId) return BadRequest("ID mismatch");
            
            var result = await _commandDispatcher.DispatchAsync<OticaSaas.Application.Features.Purchases.Reconciliations.Commands.ApplyCostApportionmentCommand, OticaSaas.Application.Common.Result>(command);
            
            if (result.IsSuccess)
                return Ok();
                
            return BadRequest(result.Error);
        }

        [HttpPost("{id}/cost-composition/recalculate")]
        public async Task<IActionResult> RecalculateCostComposition(Guid id, [FromBody] OticaSaas.Application.Features.Purchases.Reconciliations.Commands.RecalculateCostCompositionCommand command)
        {
            if (id != command.ReconciliationId) return BadRequest("ID mismatch");
            
            var result = await _commandDispatcher.DispatchAsync<OticaSaas.Application.Features.Purchases.Reconciliations.Commands.RecalculateCostCompositionCommand, OticaSaas.Application.Common.Result>(command);
            
            if (result.IsSuccess)
                return Ok();
                
            return BadRequest(result.Error);
        }

        [HttpPost("{id}/cost-composition/confirm")]
        public async Task<IActionResult> ConfirmCostComposition(Guid id, [FromBody] OticaSaas.Application.Features.Purchases.Reconciliations.Commands.ConfirmCostCompositionCommand command)
        {
            if (id != command.ReconciliationId) return BadRequest("ID mismatch");
            
            var result = await _commandDispatcher.DispatchAsync<OticaSaas.Application.Features.Purchases.Reconciliations.Commands.ConfirmCostCompositionCommand, OticaSaas.Application.Common.Result>(command);
            
            if (result.IsSuccess)
                return Ok();
                
            return BadRequest(result.Error);
        }
    }
}
