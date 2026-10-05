using System;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Domain.Entities;

public sealed class CardSettlementExpected : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid SaleId { get; set; }
    public Guid SalePaymentId { get; set; }

    public string AcquirerName { get; set; } = string.Empty; // Stone, Cielo, Rede, PagBank, Pix
    public string MerchantId { get; set; } = string.Empty;
    public string Nsu { get; set; } = string.Empty;
    public string AuthorizationCode { get; set; } = string.Empty;
    public string? PixEndToEndId { get; set; }

    public int InstallmentNumber { get; set; } = 1;
    public int TotalInstallments { get; set; } = 1;

    public decimal GrossAmount { get; set; }
    public decimal ContractedMdrRate { get; set; }
    public decimal ExpectedMdrAmount { get; set; }
    public decimal ExpectedAnticipationFeeAmount { get; set; }
    public decimal ExpectedNetAmount { get; set; }
    public decimal SettledNetAmount { get; set; }

    public DateOnly SaleDate { get; set; }
    public DateOnly ExpectedDueDate { get; set; }
    public DateOnly? ActualSettlementDate { get; set; }

    public CardSettlementStatus Status { get; set; } = CardSettlementStatus.EXPECTED;

    public Branch? Branch { get; set; }
    public Sale? Sale { get; set; }
    public SalePayment? SalePayment { get; set; }
}
