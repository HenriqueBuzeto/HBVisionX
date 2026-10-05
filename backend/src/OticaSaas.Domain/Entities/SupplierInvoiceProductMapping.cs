using System;

namespace OticaSaas.Domain.Entities
{
    public class SupplierInvoiceProductMapping : TenantEntity
    {
        public Guid SupplierId { get; set; }
        public string SupplierProductCode { get; set; } = string.Empty;
        public string CommercialUnit { get; set; } = string.Empty;
        public Guid ProductId { get; set; }
        public Guid? ProductVariantId { get; set; }
        public decimal ConversionFactor { get; set; }
        public string Status { get; set; } = string.Empty;
        public string MappingSource { get; set; } = string.Empty;
        public decimal Confidence { get; set; }
        public Guid? ApprovedBy { get; set; }
        public DateTimeOffset? ApprovedAt { get; set; }

        public DateTimeOffset ValidFrom { get; set; }
        public DateTimeOffset? InvalidatedAt { get; set; }
        public Guid? InvalidatedBy { get; set; }
        public string? InvalidationReason { get; set; }
        public int Version { get; set; }

        public Supplier? Supplier { get; set; }
        public Product? Product { get; set; }
        public ProductVariant? ProductVariant { get; set; }
    }
}
