using System;

namespace OticaSaas.Domain.Entities
{
    public class SupplierInvoiceItemTax : TenantEntity
    {
        public Guid SupplierInvoiceItemId { get; set; }
        public string TaxType { get; set; } = string.Empty; // e.g. ICMS, IPI, PIS, COFINS, ICMS_ST
        public string? Cst { get; set; }
        public string? Csosn { get; set; }
        public int TaxOrigin { get; set; }
        public decimal BaseAmount { get; set; }
        public decimal Rate { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal StBaseAmount { get; set; }
        public decimal StRate { get; set; }
        public decimal StAmount { get; set; }
        public string? AdditionalDataJson { get; set; }

        public SupplierInvoiceItem? SupplierInvoiceItem { get; set; }
    }
}
