using System;

namespace OticaSaas.Domain.Entities;

public sealed class BankStatementImport : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid BankAccountId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileHash { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty; // OFX, CNAB240, CSV, API
    public string PayloadRaw { get; set; } = string.Empty;
    public int ItemCount { get; set; }
    public DateTimeOffset ImportedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid ImportedBy { get; set; }

    public Branch? Branch { get; set; }
}
