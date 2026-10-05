using System;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

public sealed class BankStatementItem : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid BankAccountId { get; set; }
    public Guid ImportId { get; set; }

    public string FitId { get; set; } = string.Empty;
    public DateOnly TxDate { get; set; }
    public decimal Amount { get; set; }
    public string Memo { get; set; } = string.Empty;
    public string? CheckNum { get; set; }
    public string? PayeeName { get; set; }
    
    public BankStatementItemStatus Status { get; set; } = BankStatementItemStatus.PENDING;
    public string? IgnoreReason { get; set; }
    public Guid? IgnoredBy { get; set; }
    public DateTimeOffset? IgnoredAt { get; set; }

    public BankStatementImport? Import { get; set; }
    public Branch? Branch { get; set; }
}
