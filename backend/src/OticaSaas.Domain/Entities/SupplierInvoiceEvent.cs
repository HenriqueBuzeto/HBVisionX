using System;

namespace OticaSaas.Domain.Entities
{
    public class SupplierInvoiceEvent : TenantEntity
    {
        public Guid BranchId { get; set; }
        public Guid SupplierInvoiceId { get; set; }
        public string AccessKey { get; set; } = string.Empty;
        public string EventType { get; set; } = string.Empty;
        public int EventSequence { get; set; }
        public string EventCode { get; set; } = string.Empty;
        public string EventStatusCode { get; set; } = string.Empty;
        public string EventDescription { get; set; } = string.Empty;
        public string Protocol { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public DateTimeOffset RegisteredAt { get; set; }
        public Guid XmlFileId { get; set; }
        public string XmlHash { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int Version { get; set; }

        public SupplierInvoice? SupplierInvoice { get; set; }
        public SupplierInvoiceXmlFile? XmlFile { get; set; }
    }
}
