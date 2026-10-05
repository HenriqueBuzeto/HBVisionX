using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases
{
    public interface IPurchaseFinancialPlanService
    {
        Task CalculatePlanAsync(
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
            CancellationToken cancellationToken);

        Task ApplyCustomInstallmentsAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedReconciliationVersion,
            long expectedFinancialPlanVersion,
            List<CustomInstallmentDto> installments,
            CancellationToken cancellationToken);

        Task ConfirmPlanAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedReconciliationVersion,
            long expectedFinancialPlanVersion,
            string financialPlanHash,
            string idempotencyKey,
            Guid userId,
            CancellationToken cancellationToken);

        Task InvalidatePlanAsync(
            Guid tenantId,
            Guid reconciliationId,
            string reason,
            Guid userId,
            CancellationToken cancellationToken);
    }

    public class CustomInstallmentDto
    {
        public int Sequence { get; set; }
        public DateTimeOffset DueDate { get; set; }
        public decimal Amount { get; set; }
        public Guid? PaymentMethodId { get; set; }
        public Guid? FinancialAccountId { get; set; }
        public string? Notes { get; set; }
    }
}
