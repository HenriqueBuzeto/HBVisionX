using System;

namespace OticaSaas.Domain.Entities;

public class ReplenishmentDecision : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public Guid? PolicyId { get; set; }

    /// <summary>
    /// BUY, TRANSFER, NONE
    /// </summary>
    public string SuggestionType { get; set; } = "NONE";

    public decimal SuggestedQuantity { get; set; }
    public decimal ApprovedQuantity { get; set; }

    /// <summary>
    /// PENDING, APPROVED, REJECTED, IGNORED
    /// </summary>
    public string Status { get; set; } = "PENDING";

    public Guid? SourceBranchId { get; set; }
    public Guid? SupplierId { get; set; }

    public Guid? GeneratedPurchaseOrderId { get; set; }
    public Guid? GeneratedStockTransferId { get; set; }

    public string? Reason { get; set; }
    public string? RejectionReason { get; set; }
    public Guid? DecidedByUserId { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }

    public string? CalculationSnapshotJson { get; set; }

    public Branch? Branch { get; set; }
    public Product? Product { get; set; }
    public ReplenishmentPolicy? Policy { get; set; }
    public Supplier? Supplier { get; set; }
}
