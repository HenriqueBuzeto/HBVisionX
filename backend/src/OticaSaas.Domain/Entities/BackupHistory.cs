using System;

namespace OticaSaas.Domain.Entities;

public class BackupHistory : BaseEntity
{
    public string FileName { get; set; } = string.Empty;
    public string StorageProvider { get; set; } = string.Empty; // "local" or "s3"
    public string BackupType { get; set; } = "full"; // "full" or "incremental"
    public long SizeBytes { get; set; }
    public string Sha256Checksum { get; set; } = string.Empty;
    public bool Encrypted { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string Status { get; set; } = "Pending"; // "Pending", "Running", "Completed", "Failed", "Restored", "Validated"
    public long DurationMs { get; set; }
    public Guid? CreatedBy { get; set; }
    public string? ErrorMessage { get; set; }
    public string RetentionCategory { get; set; } = "daily"; // "daily", "weekly", "monthly", "manual"
    public bool IsProtected { get; set; }
}
