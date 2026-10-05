using System;

namespace OticaSaas.Domain.Entities
{
    public class PurchaseReconciliationHistory : TenantEntity
    {
        public Guid PurchaseReconciliationId { get; set; }
        
        public string FromStatus { get; set; } = string.Empty;
        public string ToStatus { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string? Reason { get; set; }
        
        public Guid PerformedBy { get; set; }
        public DateTimeOffset PerformedAt { get; set; }
        public string? CorrelationId { get; set; }
        public int Version { get; set; }
        public string? MetadataJson { get; set; }

        public PurchaseReconciliation? PurchaseReconciliation { get; set; }
    }
}
