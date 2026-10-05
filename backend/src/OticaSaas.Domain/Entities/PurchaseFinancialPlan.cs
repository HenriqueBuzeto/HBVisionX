using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities
{
    public class PurchaseFinancialPlan : AuditableEntity
    {
        public Guid BranchId { get; set; }
        public Guid PurchaseReconciliationId { get; set; }
        public Guid SupplierId { get; set; }
        
        // Configuration
        public string Status { get; set; } = "NOT_STARTED";
        public string PaymentTermType { get; set; } = "INSTALLMENTS";
        public int InstallmentCount { get; set; } = 1;
        public DateTimeOffset? FirstDueDate { get; set; }
        public int IntervalDays { get; set; } = 30;
        public Guid? ChartOfAccountId { get; set; }
        public Guid? CostCenterId { get; set; }
        public Guid? PaymentMethodId { get; set; }
        public Guid? FinancialAccountId { get; set; }
        
        // Values from Cost Composition Snapshot
        public decimal GrossAmount { get; set; }
        public decimal AdditionalExpensesAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal BonusAmount { get; set; }
        public decimal NetPayableAmount { get; set; }
        
        // Tracking
        public long Version { get; set; } = 1;
        public string? PlanHash { get; set; }
        
        public DateTimeOffset? ConfirmedAt { get; set; }
        public Guid? ConfirmedBy { get; set; }
        
        public DateTimeOffset? InvalidatedAt { get; set; }
        public Guid? InvalidatedBy { get; set; }
        public string? InvalidationReason { get; set; }

        public PurchaseReconciliation Reconciliation { get; set; } = null!;
        public ICollection<PurchaseFinancialInstallment> Installments { get; set; } = new List<PurchaseFinancialInstallment>();
        public ICollection<PurchaseFinancialPlanHistory> History { get; set; } = new List<PurchaseFinancialPlanHistory>();
    }
}
