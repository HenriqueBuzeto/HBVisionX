using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities
{
    public class SupplierInvoice : AuditableEntity
    {
        public Guid BranchId { get; set; }
        public Guid? SupplierId { get; set; }
        public Guid? SupplierCandidateId { get; set; }
        public Guid? PurchaseOrderId { get; set; }
        
        public string AccessKey { get; set; } = "00000000000000000000000000000000000000000000";
        public string InvoiceNumber { get; set; } = string.Empty;
        public string Series { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        
        public DateTime IssueDate { get; set; }
        public DateTime? OperationDate { get; set; }
        
        public string IssuerCnpj { get; set; } = string.Empty;
        public string IssuerName { get; set; } = string.Empty;
        public string RecipientCnpj { get; set; } = string.Empty;
        public string RecipientName { get; set; } = string.Empty;
        public string OperationNature { get; set; } = string.Empty;
        public string Purpose { get; set; } = string.Empty;
        
        public string Status { get; set; } = string.Empty;
        public string SchemaValidationStatus { get; set; } = string.Empty;
        public string SignatureStatus { get; set; } = string.Empty;
        public string AuthorizationStatus { get; set; } = string.Empty;
        public string? AuthorizationCode { get; set; }
        public string? AuthorizationProtocol { get; set; }
        public DateTime? AuthorizationDate { get; set; }
        
        public decimal TotalProducts { get; set; }
        public decimal FreightAmount { get; set; }
        public decimal InsuranceAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal OtherExpensesAmount { get; set; }
        public decimal TotalTaxes { get; set; }
        public decimal InvoiceTotal { get; set; }
        
        public decimal TotalAmount
        {
            get => InvoiceTotal;
            set => InvoiceTotal = value;
        }
        
        public string XmlHash { get; set; } = string.Empty;
        public Guid? OriginalXmlFileId { get; set; }
        public DateTimeOffset ImportedAt { get; set; }
        public Guid ImportedBy { get; set; }
        
        public int Version { get; set; }
        public string? XmlContent { get; set; } // Legado

        public Supplier? Supplier { get; set; }
        public SupplierCandidate? SupplierCandidate { get; set; }
        public PurchaseOrder? PurchaseOrder { get; set; }
        public SupplierInvoiceXmlFile? OriginalXmlFile { get; set; }
        
        public ICollection<SupplierInvoiceItem> Items { get; set; } = new List<SupplierInvoiceItem>();
        public ICollection<SupplierInvoiceEvent> Events { get; set; } = new List<SupplierInvoiceEvent>();
        public ICollection<SupplierInvoiceDivergence> Divergences { get; set; } = new List<SupplierInvoiceDivergence>();
    }
}
