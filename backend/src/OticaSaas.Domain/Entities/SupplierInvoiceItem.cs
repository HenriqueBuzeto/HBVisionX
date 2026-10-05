using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities
{
    public class SupplierInvoiceItem : BaseEntity
    {
        public Guid SupplierInvoiceId { get; set; }
        public int ItemNumber { get; set; }
        public string SupplierProductCode { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Ncm { get; set; } = string.Empty;
        public string? Cest { get; set; }
        public string Cfop { get; set; } = string.Empty;
        public int Origin { get; set; }
        public string CommercialUnit { get; set; } = string.Empty;
        public decimal CommercialQuantity { get; set; }
        public decimal CommercialUnitValue { get; set; }
        public string TaxableUnit { get; set; } = string.Empty;
        public decimal TaxableQuantity { get; set; }
        public decimal TaxableUnitValue { get; set; }
        public string? Gtin { get; set; }
        public string? TaxableGtin { get; set; }
        public decimal ProductTotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Freight { get; set; }
        public decimal Insurance { get; set; }
        public decimal OtherExpenses { get; set; }

        public Guid? ProductId { get; set; }
        public Guid? ProductVariantId { get; set; }
        public Guid? PurchaseOrderItemId { get; set; }
        public string MappingStatus { get; set; } = string.Empty;

        // Snapshots de Mapeamento e Conversão
        public decimal ConversionFactorSnapshot { get; set; }
        public string StockUnit { get; set; } = string.Empty;
        public decimal CalculatedStockQuantity { get; set; }
        public string? MappingSourceSnapshot { get; set; }
        public decimal MappingConfidenceSnapshot { get; set; }
        public Guid? MappingApprovedBySnapshot { get; set; }
        public DateTimeOffset? MappingApprovedAtSnapshot { get; set; }

        public SupplierInvoice? SupplierInvoice { get; set; }
        public Product? Product { get; set; }
        public ProductVariant? ProductVariant { get; set; }
        public PurchaseOrderItem? PurchaseOrderItem { get; set; }
        public ICollection<SupplierInvoiceItemTax> Taxes { get; set; } = new List<SupplierInvoiceItemTax>();
    }
}
