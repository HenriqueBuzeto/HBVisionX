using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases
{
    public class PurchaseFinancialPlanService : IPurchaseFinancialPlanService
    {
        private readonly AppDbContext _dbContext;

        public PurchaseFinancialPlanService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task CalculatePlanAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedReconciliationVersion,
            string paymentTermType,
            int installmentCount,
            DateTimeOffset? firstDueDate,
            int intervalDays,
            Guid? chartOfAccountId,
            Guid? costCenterId,
            Guid? paymentMethodId,
            Guid? financialAccountId,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(r => r.FinancialPlan)
                .ThenInclude(fp => fp!.Installments)
                .FirstOrDefaultAsync(r => r.Id == reconciliationId && r.TenantId == tenantId, cancellationToken);

            if (rec == null) throw new InvalidOperationException("Reconciliation not found.");
            if (rec.Version != expectedReconciliationVersion) throw new InvalidOperationException("Concurrency conflict.");
            if (rec.CostCompositionStatus != "CONFIRMED") throw new InvalidOperationException("Cost Composition must be confirmed first.");
            
            if (rec.FinancialPlan != null && rec.FinancialPlan.Status == "CONFIRMED")
                throw new InvalidOperationException("Financial plan is already confirmed.");

            var plan = rec.FinancialPlan;
            if (plan == null)
            {
                plan = new PurchaseFinancialPlan
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = rec.BranchId,
                    PurchaseReconciliationId = rec.Id,
                    SupplierId = rec.SupplierId,
                    Status = "CALCULATED",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = rec.CreatedBy // simplification
                };
                _dbContext.PurchaseFinancialPlans.Add(plan);
            }
            else
            {
                plan.Status = "CALCULATED";
                plan.UpdatedAt = DateTimeOffset.UtcNow;
                _dbContext.PurchaseFinancialInstallments.RemoveRange(plan.Installments);
                plan.Installments.Clear();
            }

            plan.GrossAmount = rec.TotalRecognizedAmount;
            plan.AdditionalExpensesAmount = rec.RecognizedFreightAmount + rec.RecognizedInsuranceAmount + rec.RecognizedOtherExpensesAmount;
            plan.DiscountAmount = rec.RecognizedDiscountAmount;
            plan.BonusAmount = rec.RecognizedBonusAmount;
            plan.NetPayableAmount = rec.FinalAcquisitionCost; // Assuming this includes everything

            plan.PaymentTermType = paymentTermType;
            plan.InstallmentCount = installmentCount;
            plan.FirstDueDate = firstDueDate;
            plan.IntervalDays = intervalDays;
            plan.ChartOfAccountId = chartOfAccountId;
            plan.CostCenterId = costCenterId;
            plan.PaymentMethodId = paymentMethodId;
            plan.FinancialAccountId = financialAccountId;

            if (paymentTermType == "CASH" || paymentTermType == "INSTALLMENTS")
            {
                if (installmentCount <= 0) installmentCount = 1;
                decimal baseInstallmentAmount = Math.Round(plan.NetPayableAmount / installmentCount, 2);
                decimal remainder = plan.NetPayableAmount - (baseInstallmentAmount * installmentCount);

                DateTimeOffset currentDueDate = firstDueDate ?? DateTimeOffset.UtcNow;

                for (int i = 1; i <= installmentCount; i++)
                {
                    decimal amount = baseInstallmentAmount;
                    if (i == installmentCount)
                    {
                        amount += remainder; // Apply deterministic remainder to the last installment
                    }

                    var inst = new PurchaseFinancialInstallment
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        PurchaseFinancialPlanId = plan.Id,
                        Sequence = i,
                        DueDate = currentDueDate,
                        Amount = amount,
                        PaymentMethodId = paymentMethodId,
                        FinancialAccountId = financialAccountId,
                        CreatedAt = DateTimeOffset.UtcNow,
                        UpdatedAt = DateTimeOffset.UtcNow,
                        CreatedBy = plan.CreatedBy
                    };
                    plan.Installments.Add(inst);

                    if (paymentTermType == "INSTALLMENTS")
                    {
                        currentDueDate = currentDueDate.AddDays(intervalDays > 0 ? intervalDays : 30);
                    }
                }
            }

            plan.Version++;
            rec.Version++;
            
            UpdatePlanHash(plan);

            _dbContext.PurchaseFinancialPlanHistory.Add(new PurchaseFinancialPlanHistory
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PurchaseFinancialPlanId = plan.Id,
                Action = "PLAN_CALCULATED",
                Version = plan.Version,
                PerformedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task ApplyCustomInstallmentsAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedReconciliationVersion,
            long expectedFinancialPlanVersion,
            List<CustomInstallmentDto> installments,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(r => r.FinancialPlan)
                .ThenInclude(fp => fp!.Installments)
                .FirstOrDefaultAsync(r => r.Id == reconciliationId && r.TenantId == tenantId, cancellationToken);

            if (rec == null || rec.FinancialPlan == null) throw new InvalidOperationException("Plan not found.");
            if (rec.Version != expectedReconciliationVersion) throw new InvalidOperationException("Concurrency conflict.");
            if (rec.FinancialPlan.Version != expectedFinancialPlanVersion) throw new InvalidOperationException("Financial Plan Concurrency conflict.");
            if (rec.FinancialPlan.Status == "CONFIRMED") throw new InvalidOperationException("Financial plan is already confirmed.");

            var plan = rec.FinancialPlan;
            
            decimal sum = installments.Sum(i => i.Amount);
            if (Math.Round(sum, 2) != Math.Round(plan.NetPayableAmount, 2))
                throw new InvalidOperationException($"Sum of installments ({sum}) does not match net payable amount ({plan.NetPayableAmount}).");

            if (installments.Any(i => i.Amount < 0))
                throw new InvalidOperationException("Negative installments are not allowed.");

            var uniqueSequences = installments.Select(i => i.Sequence).Distinct().Count();
            if (uniqueSequences != installments.Count)
                throw new InvalidOperationException("Duplicate installment sequences are not allowed.");

            _dbContext.PurchaseFinancialInstallments.RemoveRange(plan.Installments);
            plan.Installments.Clear();

            foreach (var inst in installments.OrderBy(i => i.Sequence))
            {
                plan.Installments.Add(new PurchaseFinancialInstallment
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PurchaseFinancialPlanId = plan.Id,
                    Sequence = inst.Sequence,
                    DueDate = inst.DueDate,
                    Amount = inst.Amount,
                    PaymentMethodId = inst.PaymentMethodId,
                    FinancialAccountId = inst.FinancialAccountId,
                    Notes = inst.Notes,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = plan.CreatedBy
                });
            }

            plan.PaymentTermType = "CUSTOM";
            plan.InstallmentCount = installments.Count;
            plan.FirstDueDate = installments.OrderBy(i => i.Sequence).FirstOrDefault()?.DueDate;
            
            plan.Version++;
            rec.Version++;
            
            UpdatePlanHash(plan);

            _dbContext.PurchaseFinancialPlanHistory.Add(new PurchaseFinancialPlanHistory
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PurchaseFinancialPlanId = plan.Id,
                Action = "CUSTOM_INSTALLMENTS_APPLIED",
                Version = plan.Version,
                PerformedAt = DateTimeOffset.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task ConfirmPlanAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedReconciliationVersion,
            long expectedFinancialPlanVersion,
            string financialPlanHash,
            string idempotencyKey,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(r => r.FinancialPlan)
                .ThenInclude(fp => fp!.Installments)
                .FirstOrDefaultAsync(r => r.Id == reconciliationId && r.TenantId == tenantId, cancellationToken);

            if (rec == null || rec.FinancialPlan == null) throw new InvalidOperationException("Plan not found.");
            var plan = rec.FinancialPlan;

            if (plan.Status == "CONFIRMED" && plan.PlanHash == financialPlanHash)
                return; // Idempotent

            if (rec.Version != expectedReconciliationVersion) throw new InvalidOperationException("Concurrency conflict on reconciliation.");
            if (plan.Version != expectedFinancialPlanVersion) throw new InvalidOperationException("Concurrency conflict on plan.");
            
            if (plan.Status != "CALCULATED") throw new InvalidOperationException("Plan must be in CALCULATED state to confirm.");
            if (plan.PlanHash != financialPlanHash) throw new InvalidOperationException("STALE_FINANCIAL_PLAN: Plan hash mismatch.");

            plan.Status = "CONFIRMED";
            plan.ConfirmedAt = DateTimeOffset.UtcNow;
            plan.ConfirmedBy = userId;
            plan.Version++;
            rec.Version++;

            _dbContext.PurchaseFinancialPlanHistory.Add(new PurchaseFinancialPlanHistory
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PurchaseFinancialPlanId = plan.Id,
                Action = "PLAN_CONFIRMED",
                Version = plan.Version,
                PerformedAt = DateTimeOffset.UtcNow,
                PerformedBy = userId
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task InvalidatePlanAsync(
            Guid tenantId,
            Guid reconciliationId,
            string reason,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var rec = await _dbContext.PurchaseReconciliations
                .Include(r => r.FinancialPlan)
                .FirstOrDefaultAsync(r => r.Id == reconciliationId && r.TenantId == tenantId, cancellationToken);

            if (rec == null || rec.FinancialPlan == null) throw new InvalidOperationException("Plan not found.");
            
            var plan = rec.FinancialPlan;
            if (plan.Status == "INVALIDATED") return;
            if (plan.Status == "POSTED") throw new InvalidOperationException("Cannot invalidate POSTED plan.");

            plan.Status = "INVALIDATED";
            plan.InvalidatedAt = DateTimeOffset.UtcNow;
            plan.InvalidatedBy = userId;
            plan.InvalidationReason = reason;
            plan.Version++;
            rec.Version++;

            _dbContext.PurchaseFinancialPlanHistory.Add(new PurchaseFinancialPlanHistory
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PurchaseFinancialPlanId = plan.Id,
                Action = "PLAN_INVALIDATED",
                Details = reason,
                Version = plan.Version,
                PerformedAt = DateTimeOffset.UtcNow,
                PerformedBy = userId
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        private void UpdatePlanHash(PurchaseFinancialPlan plan)
        {
            var hashBuilder = new System.Text.StringBuilder();
            hashBuilder.Append($"FP_{plan.Id}_V{plan.Version}_{plan.NetPayableAmount}_{plan.InstallmentCount}_{plan.PaymentTermType}_");
            foreach (var inst in plan.Installments.OrderBy(i => i.Sequence))
            {
                hashBuilder.Append($"I_{inst.Sequence}_{inst.Amount}_{inst.DueDate:yyyyMMdd}_");
            }
            
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var hashBytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(hashBuilder.ToString()));
                plan.PlanHash = Convert.ToBase64String(hashBytes);
            }
        }
    }
}
