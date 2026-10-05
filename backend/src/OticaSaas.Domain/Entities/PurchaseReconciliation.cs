using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities
{
    public class PurchaseReconciliation : AuditableEntity
    {
        public Guid BranchId { get; set; }
        public Guid SupplierId { get; set; }
        public Guid SupplierInvoiceId { get; set; }
        public int ReconciliationCycle { get; set; } = 1;

        public string Number { get; set; } = string.Empty;
        public string Status { get; set; } = "PENDING_PHYSICAL_RECEIPT";
        public int Version { get; set; } = 1;

        public Guid? PrimaryPurchaseOrderId { get; set; }
        public string? CreationIdempotencyKey { get; set; }
        public Guid? PostingId { get; set; }

        public DateTimeOffset? ReviewStartedAt { get; set; }
        public Guid? ReviewStartedBy { get; set; }
        
        public DateTimeOffset? SubmittedForApprovalAt { get; set; }
        
        public DateTimeOffset? PostedAt { get; set; }
        public Guid? PostedBy { get; set; }
        
        public DateTimeOffset? ReversedAt { get; set; }
        public Guid? ReversedBy { get; set; }
        
        public string? ReturnReason { get; set; }
        public string? ReversalReason { get; set; }

        // Financial & Cost Totals (Cost Composition)
        public decimal InvoiceFreightAmount { get; set; }
        public decimal RecognizedFreightAmount { get; set; }

        public decimal InvoiceInsuranceAmount { get; set; }
        public decimal RecognizedInsuranceAmount { get; set; }

        public decimal InvoiceOtherExpensesAmount { get; set; }
        public decimal RecognizedOtherExpensesAmount { get; set; }

        public decimal InvoiceDiscountAmount { get; set; }
        public decimal RecognizedDiscountAmount { get; set; }

        public decimal RecognizedBonusAmount { get; set; }

        public decimal TotalRecognizedAmount { get; set; }
        public decimal FinalAcquisitionCost { get; set; }

        // Cost Composition Lifecycle
        public string CostCompositionStatus { get; set; } = "NOT_STARTED";
        public int CostCompositionVersion { get; set; } = 0;
        public string? CostCompositionHash { get; set; }
        public DateTimeOffset? CostCalculatedAt { get; set; }
        public Guid? CostCalculatedBy { get; set; }

        // Fiscal / Future Integrations
        public string FiscalValidationStatus { get; set; } = "NOT_REQUIRED";
        public string FiscalPostingStatus { get; set; } = "NOT_CONFIGURED";
        public string TaxReviewStatus { get; set; } = "PENDING_FUTURE_MODULE";
        public string? FiscalProviderReference { get; set; }
        public string? FiscalMetadataJson { get; set; }

        // Relationships
        public Supplier? Supplier { get; set; }
        public SupplierInvoice? SupplierInvoice { get; set; }
        public PurchaseOrder? PrimaryPurchaseOrder { get; set; }

        public ICollection<PurchaseReconciliationPurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseReconciliationPurchaseOrder>();
        public ICollection<PurchaseReconciliationReceipt> Receipts { get; set; } = new List<PurchaseReconciliationReceipt>();
        public ICollection<PurchaseReconciliationItem> Items { get; set; } = new List<PurchaseReconciliationItem>();
        public ICollection<PurchaseReconciliationDivergence> Divergences { get; set; } = new List<PurchaseReconciliationDivergence>();
        public ICollection<PurchaseReconciliationHistory> History { get; set; } = new List<PurchaseReconciliationHistory>();
        public ICollection<PurchaseCostAllocation> CostAllocations { get; set; } = new List<PurchaseCostAllocation>();
        
        public PurchaseFinancialPlan? FinancialPlan { get; set; }
    }
}
