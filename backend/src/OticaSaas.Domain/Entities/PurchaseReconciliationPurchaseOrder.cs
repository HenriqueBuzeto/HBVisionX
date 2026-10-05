using System;

namespace OticaSaas.Domain.Entities
{
    public class PurchaseReconciliationPurchaseOrder : AuditableEntity
    {
        public Guid BranchId { get; set; }
        public Guid PurchaseReconciliationId { get; set; }
        public Guid PurchaseOrderId { get; set; }
        
        public bool IsPrimary { get; set; }
        public DateTimeOffset LinkedAt { get; set; }
        public Guid? LinkedBy { get; set; }

        public PurchaseReconciliation? PurchaseReconciliation { get; set; }
        public PurchaseOrder? PurchaseOrder { get; set; }
    }
}
