using System;

namespace OticaSaas.Domain.Entities
{
    public class SupplierInvoiceStatusHistory : AuditableEntity
    {
        public Guid SupplierInvoiceId { get; set; }
        public string PreviousStatus { get; set; } = string.Empty;
        public string NextStatus { get; set; } = string.Empty;
        public Guid ChangedBy { get; set; }
        public DateTimeOffset ChangedAt { get; set; } = DateTimeOffset.UtcNow;
        public string? Reason { get; set; }

        public SupplierInvoice? SupplierInvoice { get; set; }
    }
}
