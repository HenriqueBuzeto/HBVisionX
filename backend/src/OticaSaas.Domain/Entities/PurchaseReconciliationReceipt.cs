using System;

namespace OticaSaas.Domain.Entities
{
    public class PurchaseReconciliationReceipt : AuditableEntity
    {
        public Guid BranchId { get; set; }
        public Guid PurchaseReconciliationId { get; set; }
        public Guid PurchaseReceiptId { get; set; }
        
        public bool IsActive { get; set; } = true;
        public DateTimeOffset LinkedAt { get; set; }
        public Guid? LinkedBy { get; set; }

        public PurchaseReconciliation? PurchaseReconciliation { get; set; }
        public PurchaseReceipt? PurchaseReceipt { get; set; }
    }
}
