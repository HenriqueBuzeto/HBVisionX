using System;

namespace OticaSaas.Domain.Entities
{
    public class SupplierInvoiceImportJob : TenantEntity
    {
        public Guid BranchId { get; set; }
        public Guid? SupplierInvoiceId { get; set; }
        public string Status { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public long ContentLength { get; set; }
        public string XmlHash { get; set; } = string.Empty;
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
        public DateTimeOffset? FailedAt { get; set; }
        public string? FailureCode { get; set; }
        public string? FailureMessage { get; set; }
        public int AttemptCount { get; set; } = 1;
        public string IdempotencyKey { get; set; } = string.Empty;
        public Guid CorrelationId { get; set; }
        public int Version { get; set; }

        public string? TemporaryStorageKey { get; set; }
        public string? FinalStorageKey { get; set; }
        public string? StorageStatus { get; set; }
        public bool CleanupRequired { get; set; }
        public string? LastStorageError { get; set; }
        public DateTimeOffset? NextRetryAt { get; set; }

        public string? LockedBy { get; set; }
        public DateTimeOffset? LockedAt { get; set; }
        public DateTimeOffset? LeaseExpiresAt { get; set; }
        public DateTimeOffset? LastHeartbeatAt { get; set; }
        public int MaxAttempts { get; set; } = 5;

        public SupplierInvoice? SupplierInvoice { get; set; }
    }
}
