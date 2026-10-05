using System;

namespace OticaSaas.Domain.Entities
{
    public class PurchaseReconciliationDivergence : AuditableEntity
    {
        public Guid PurchaseReconciliationId { get; set; }
        public Guid? PurchaseReconciliationItemId { get; set; }

        public string Code { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty; 
        public string Description { get; set; } = string.Empty;
        public string Severity { get; set; } = "MEDIUM";
        public string Status { get; set; } = "OPEN"; // OPEN, RESOLVED, OVERRIDDEN, INVALIDATED
        public bool IsActive { get; set; } = true;

        public decimal? ExpectedValue { get; set; }
        public decimal? ActualValue { get; set; }
        public decimal? AbsoluteDifference { get; set; }
        public decimal? PercentageDifference { get; set; }
        public bool BlocksApproval { get; set; }

        public long SourceVersion { get; set; } = 1;
        public long EngineVersion { get; set; } = 1;

        public DateTimeOffset DetectedAt { get; set; }
        public Guid? DetectedBy { get; set; }

        public string? ResolutionType { get; set; }
        public string? ResolutionReason { get; set; }
        public DateTimeOffset? ResolvedAt { get; set; }
        public Guid? ResolvedBy { get; set; }
        public bool WasOverride { get; set; }

        public string? InvalidationReason { get; set; }
        public DateTimeOffset? InvalidatedAt { get; set; }
        public Guid? InvalidatedBy { get; set; }

        public PurchaseReconciliation? PurchaseReconciliation { get; set; }
        public PurchaseReconciliationItem? PurchaseReconciliationItem { get; set; }
    }
}
