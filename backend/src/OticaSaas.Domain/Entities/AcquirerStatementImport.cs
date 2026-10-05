using System;

namespace OticaSaas.Domain.Entities;

public sealed class AcquirerStatementImport : AuditableEntity
{
    public Guid BranchId { get; set; }
    public string AcquirerName { get; set; } = string.Empty;
    public string MerchantId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string FileHash { get; set; } = string.Empty;
    public string PayloadRaw { get; set; } = string.Empty;
    public int ItemCount { get; set; }
    public DateTimeOffset ImportedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid ImportedBy { get; set; }

    public Branch? Branch { get; set; }
}
