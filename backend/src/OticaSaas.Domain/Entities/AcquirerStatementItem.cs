using System;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

public sealed class AcquirerStatementItem : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid ImportId { get; set; }

    public string AcquirerName { get; set; } = string.Empty;
    public string MerchantId { get; set; } = string.Empty;
    public string Nsu { get; set; } = string.Empty;
    public string AuthorizationCode { get; set; } = string.Empty;
    public string? PixEndToEndId { get; set; }

    public int InstallmentNumber { get; set; } = 1;
    public decimal GrossAmount { get; set; }
    public decimal MdrAmount { get; set; }
    public decimal AnticipationFeeAmount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal FeeDiscrepancyAmount { get; set; }

    public DateOnly TransactionDate { get; set; }
    public DateOnly SettlementDate { get; set; }

    public AcquirerStatementItemStatus Status { get; set; } = AcquirerStatementItemStatus.PENDING;
    public string? IgnoreReason { get; set; }
    public Guid? IgnoredBy { get; set; }
    public DateTimeOffset? IgnoredAt { get; set; }

    public AcquirerStatementImport? Import { get; set; }
    public Branch? Branch { get; set; }
}
