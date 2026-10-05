using System;

namespace OticaSaas.Domain.Entities;

public class StockReservation
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }

    public decimal Quantity { get; set; }
    public decimal ConsumedQuantity { get; set; }
    public decimal ReleasedQuantity { get; set; }

    /// <summary>
    /// ACTIVE, PARTIALLY_CONSUMED, CONSUMED, RELEASED, EXPIRED, CANCELED
    /// </summary>
    public string Status { get; set; } = string.Empty;

    public string ReferenceType { get; set; } = string.Empty;
    public Guid ReferenceId { get; set; }

    public Guid? CustomerId { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }

    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Guid? ReleasedBy { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }

    public string? CorrelationId { get; set; }
    
    // Concurrency Token
    public long Version { get; set; } = 1;
}
