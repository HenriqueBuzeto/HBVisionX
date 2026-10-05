using System;

namespace OticaSaas.Domain.Entities
{
    public class SupplierInvoiceXmlFile : AuditableEntity
    {
        public Guid BranchId { get; set; }
        public Guid? SupplierInvoiceId { get; set; }
        public Guid ImportJobId { get; set; }
        public string StorageProvider { get; set; } = string.Empty;
        public string StorageKey { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public string Hash { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public DateTimeOffset UploadedAt { get; set; }
        public Guid UploadedBy { get; set; }
        public bool IsOriginal { get; set; } = true;
        public string RetentionStatus { get; set; } = string.Empty;
        
        public int Version { get; set; }

        public SupplierInvoice? SupplierInvoice { get; set; }
        public SupplierInvoiceImportJob? ImportJob { get; set; }
    }
}
