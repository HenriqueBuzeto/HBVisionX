using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities
{
    public class PurchaseReconciliationItem : AuditableEntity
    {
        public Guid PurchaseReconciliationId { get; set; }
        public Guid? ProductId { get; set; }
        public Guid? ProductVariantId { get; set; }
        public Guid? PrimaryPurchaseOrderItemId { get; set; }
        public Guid? SupplierInvoiceItemId { get; set; }

        // Snapshots
        public string? ProductNameSnapshot { get; set; }
        public string? VariantNameSnapshot { get; set; }
        public string? SkuSnapshot { get; set; }
        public string? GtinSnapshot { get; set; }
        public string? SupplierCodeSnapshot { get; set; }
        public string? CommercialUnitSnapshot { get; set; }
        public string? StockUnitSnapshot { get; set; }
        public decimal ConversionFactorSnapshot { get; set; } = 1;

        // Quantities
        public decimal OrderedQuantity { get; set; }
        public decimal InvoicedQuantity { get; set; }
        public decimal ReceivedQuantity { get; set; } // Consolidated from Receipts
        public decimal AcceptedQuantity { get; set; }
        public decimal QuarantineQuantity { get; set; }
        public decimal RejectedQuantity { get; set; }
        public decimal RecognizedQuantity { get; set; } // Represents the PAID quantity
        public decimal BonusQuantity { get; set; } // Explicitly free/bonus quantity

        // Values
        public decimal OrderedUnitPrice { get; set; }
        public decimal InvoicedUnitPrice { get; set; }
        public decimal RecognizedUnitPrice { get; set; }
        
        // Weight
        public decimal UnitWeightSnapshot { get; set; }
        public decimal TotalWeightSnapshot { get; set; }
        public string? WeightUnitSnapshot { get; set; }
        public string? WeightSource { get; set; }
        public DateTimeOffset? WeightCapturedAt { get; set; }

        // Cost Composition
        public decimal BaseItemAmount { get; set; }
        public decimal AllocatedFreight { get; set; }
        public decimal AllocatedInsurance { get; set; }
        public decimal AllocatedOtherExpenses { get; set; }
        public decimal AllocatedGlobalDiscount { get; set; }
        public decimal AllocatedBonus { get; set; }
        public decimal FinalItemAcquisitionCost { get; set; }
        public decimal FinalUnitCost { get; set; }
        public int CostSnapshotVersion { get; set; }

        // Relationships
        public PurchaseReconciliation? PurchaseReconciliation { get; set; }
        public Product? Product { get; set; }
        public ProductVariant? ProductVariant { get; set; }
        public PurchaseOrderItem? PrimaryPurchaseOrderItem { get; set; }
        public SupplierInvoiceItem? SupplierInvoiceItem { get; set; }
        
        public ICollection<PurchaseReconciliationItemReceipt> Receipts { get; set; } = new List<PurchaseReconciliationItemReceipt>();
        public ICollection<PurchaseReconciliationDivergence> Divergences { get; set; } = new List<PurchaseReconciliationDivergence>();
        public ICollection<PurchaseCostAllocation> CostAllocations { get; set; } = new List<PurchaseCostAllocation>();
    }
}
