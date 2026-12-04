using System;

namespace OticaSaas.Domain.Entities;

public class StockTransferDiscrepancy : AuditableEntity
{
    public Guid StockTransferId { get; set; }
    public Guid StockTransferItemId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }

    public decimal ExpectedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal DiscrepancyQuantity { get; set; }

    /// <summary>
    /// SHORTAGE (Falta), EXCESS (Sobra), DAMAGED (Avaria)
    /// </summary>
    public string DiscrepancyType { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }

    /// <summary>
    /// PENDING, RESOLVED, WRITTEN_OFF, REVERSAL_REQUESTED
    /// </summary>
    public string Status { get; set; } = "PENDING";

    public Guid ReportedBy { get; set; }
    public DateTimeOffset ReportedAt { get; set; }

    public Guid? ResolvedBy { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public string? ResolutionNotes { get; set; }

    public StockTransfer StockTransfer { get; set; } = null!;
    public StockTransferItem StockTransferItem { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
