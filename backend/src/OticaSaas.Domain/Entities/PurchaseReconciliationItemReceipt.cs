using System;

namespace OticaSaas.Domain.Entities
{
    public class PurchaseReconciliationItemReceipt : AuditableEntity
    {
        public Guid PurchaseReconciliationItemId { get; set; }
        public Guid PurchaseReceiptItemId { get; set; }

        public decimal ReceivedQuantity { get; set; }
        public decimal AcceptedQuantity { get; set; }
        public decimal QuarantineQuantity { get; set; }
        public decimal RejectedQuantity { get; set; }

        public PurchaseReconciliationItem? PurchaseReconciliationItem { get; set; }
        public PurchaseReceiptItem? PurchaseReceiptItem { get; set; }
    }
}
