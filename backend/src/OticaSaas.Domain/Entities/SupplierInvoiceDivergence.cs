using System;

namespace OticaSaas.Domain.Entities
{
    public class SupplierInvoiceDivergence : TenantEntity
    {
        public Guid BranchId { get; set; }
        public Guid SupplierInvoiceId { get; set; }
        public Guid? SupplierInvoiceItemId { get; set; }
        public Guid? PurchaseOrderId { get; set; }
        public Guid? PurchaseOrderItemId { get; set; }
        public string DivergenceType { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty;
        public string? ExpectedValue { get; set; }
        public string? ActualValue { get; set; }
        public decimal? DifferenceValue { get; set; }
        public string Status { get; set; } = "OPEN";
        public DateTimeOffset DetectedAt { get; set; }
        public Guid? ResolvedBy { get; set; }
        public DateTimeOffset? ResolvedAt { get; set; }
        public string? ResolutionType { get; set; }
        public string? ResolutionReason { get; set; }

        public bool WasOverride { get; set; }
        public int InvoiceVersion { get; set; }
        public DateTimeOffset? InvalidatedAt { get; set; }
        public string? InvalidatedReason { get; set; }

        public SupplierInvoice? SupplierInvoice { get; set; }
        public SupplierInvoiceItem? SupplierInvoiceItem { get; set; }
        public PurchaseOrder? PurchaseOrder { get; set; }
        public PurchaseOrderItem? PurchaseOrderItem { get; set; }
    }
}
