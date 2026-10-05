using System;

namespace OticaSaas.Domain.Entities
{
    public class PurchaseCostAllocation : AuditableEntity
    {
        public Guid PurchaseReconciliationId { get; set; }
        public Guid? PurchaseReconciliationItemId { get; set; } // Null if it's a summary line instead of per-item allocation, but typically bound to an item

        public string CostType { get; set; } = string.Empty; // FREIGHT, INSURANCE, OTHER_EXPENSE, GLOBAL_DISCOUNT, GLOBAL_BONUS
        public string AllocationMethod { get; set; } = "BY_VALUE"; // BY_VALUE, BY_QUANTITY, BY_WEIGHT, MANUAL

        public decimal SourceAmount { get; set; }
        public decimal AllocationBasisValue { get; set; }
        
        public decimal CalculatedRawAmount { get; set; }
        public decimal AllocatedAmount { get; set; }
        public decimal FractionalRemainder { get; set; }
        
        public bool IsResidualAdjustment { get; set; }
        public decimal? ManualAmount { get; set; }
        
        public string? Reason { get; set; }
        public int Version { get; set; } = 1;
        public int CostCompositionVersion { get; set; } = 1;
        
        public string Status { get; set; } = "ACTIVE"; // ACTIVE, INVALIDATED
        public DateTimeOffset? InvalidatedAt { get; set; }
        public Guid? InvalidatedBy { get; set; }
        public string? InvalidationReason { get; set; }
        public int? SupersededByVersion { get; set; }

        public PurchaseReconciliation? PurchaseReconciliation { get; set; }
        public PurchaseReconciliationItem? PurchaseReconciliationItem { get; set; }
    }
}
