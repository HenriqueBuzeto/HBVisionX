using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Security;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/purchase-reconciliations/{reconciliationId}/financial-plan")]
    public class PurchaseFinancialPlanController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IPurchaseFinancialPlanService _financialPlanService;

        public PurchaseFinancialPlanController(AppDbContext db, IPurchaseFinancialPlanService financialPlanService)
        {
            _db = db;
            _financialPlanService = financialPlanService;
        }

        [HttpGet]
        public async Task<IActionResult> GetPlan(Guid reconciliationId, CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

            var plan = await _db.PurchaseFinancialPlans
                .AsNoTracking()
                .Include(p => p.Installments)
                .Include(p => p.History)
                .FirstOrDefaultAsync(p => p.PurchaseReconciliationId == reconciliationId && p.TenantId == tenantId, cancellationToken);

            if (plan == null) return NotFound();

            var result = new
            {
                plan.Id,
                plan.PurchaseReconciliationId,
                plan.Status,
                plan.PaymentTermType,
                plan.InstallmentCount,
                plan.FirstDueDate,
                plan.IntervalDays,
                plan.ChartOfAccountId,
                plan.CostCenterId,
                plan.PaymentMethodId,
                plan.FinancialAccountId,
                plan.GrossAmount,
                plan.AdditionalExpensesAmount,
                plan.DiscountAmount,
                plan.BonusAmount,
                plan.NetPayableAmount,
                plan.Version,
                plan.PlanHash,
                plan.ConfirmedAt,
                plan.InvalidatedAt,
                plan.InvalidationReason,
                Installments = plan.Installments.OrderBy(i => i.Sequence).Select(i => new
                {
                    i.Id,
                    i.Sequence,
                    i.DueDate,
                    i.Amount,
                    i.PaymentMethodId,
                    i.FinancialAccountId,
                    i.Notes
                }).ToList(),
                History = plan.History.OrderByDescending(h => h.PerformedAt).Select(h => new
                {
                    h.Action,
                    h.Details,
                    h.PerformedAt,
                    h.Version
                }).ToList()
            };

            return Ok(result);
        }

        [HttpPost("calculate")]
        public async Task<IActionResult> CalculatePlan(
            Guid reconciliationId,
            [FromBody] CalculatePlanRequest request,
            CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

            await _financialPlanService.CalculatePlanAsync(
                tenantId: tenantId,
                reconciliationId: reconciliationId,
                expectedReconciliationVersion: request.ExpectedReconciliationVersion,
                paymentTermType: request.PaymentTermType,
                installmentCount: request.InstallmentCount,
                firstDueDate: request.FirstDueDate,
                intervalDays: request.IntervalDays,
                chartOfAccountId: request.ChartOfAccountId,
                costCenterId: request.CostCenterId,
                paymentMethodId: request.PaymentMethodId,
                financialAccountId: request.FinancialAccountId,
                cancellationToken: cancellationToken);

            return Ok(new { Success = true });
        }

        [HttpPost("custom-installments")]
        public async Task<IActionResult> ApplyCustomInstallments(
            Guid reconciliationId,
            [FromBody] ApplyCustomInstallmentsRequest request,
            CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

            await _financialPlanService.ApplyCustomInstallmentsAsync(
                tenantId: tenantId,
                reconciliationId: reconciliationId,
                expectedReconciliationVersion: request.ExpectedReconciliationVersion,
                expectedFinancialPlanVersion: request.ExpectedFinancialPlanVersion,
                installments: request.Installments,
                cancellationToken: cancellationToken);

            return Ok(new { Success = true });
        }

        [HttpPost("confirm")]
        public async Task<IActionResult> ConfirmPlan(
            Guid reconciliationId,
            [FromBody] ConfirmPlanRequest request,
            CancellationToken cancellationToken)
        {
            var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
            var userId = TenantUserResolver.GetUserId(User);

            await _financialPlanService.ConfirmPlanAsync(
                tenantId: tenantId,
                reconciliationId: reconciliationId,
                expectedReconciliationVersion: request.ExpectedReconciliationVersion,
                expectedFinancialPlanVersion: request.ExpectedFinancialPlanVersion,
                financialPlanHash: request.FinancialPlanHash,
                idempotencyKey: request.IdempotencyKey,
                userId: userId,
                cancellationToken: cancellationToken);

            return Ok(new { Success = true });
        }
    }

    public class CalculatePlanRequest
    {
        public long ExpectedReconciliationVersion { get; set; }
        public string PaymentTermType { get; set; } = "INSTALLMENTS";
        public int InstallmentCount { get; set; }
        public DateTimeOffset? FirstDueDate { get; set; }
        public int IntervalDays { get; set; }
        public Guid? ChartOfAccountId { get; set; }
        public Guid? CostCenterId { get; set; }
        public Guid? PaymentMethodId { get; set; }
        public Guid? FinancialAccountId { get; set; }
    }

    public class ApplyCustomInstallmentsRequest
    {
        public long ExpectedReconciliationVersion { get; set; }
        public long ExpectedFinancialPlanVersion { get; set; }
        public List<CustomInstallmentDto> Installments { get; set; } = new();
    }

    public class ConfirmPlanRequest
    {
        public long ExpectedReconciliationVersion { get; set; }
        public long ExpectedFinancialPlanVersion { get; set; }
        public string FinancialPlanHash { get; set; } = null!;
        public string IdempotencyKey { get; set; } = null!;
    }
}
