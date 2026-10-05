using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class StockTransfer
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string TransferNumber { get; set; } = string.Empty;
    
    public Guid OriginBranchId { get; set; }
    public Guid OriginWarehouseId { get; set; }
    
    public Guid DestinationBranchId { get; set; }
    public Guid DestinationWarehouseId { get; set; }
    
    /// <summary>
    /// DRAFT, REQUESTED, APPROVED, DISPATCHED, IN_TRANSIT, PARTIALLY_RECEIVED, RECEIVED, CANCELED, REJECTED
    /// </summary>
    public string Status { get; set; } = string.Empty;

    public Guid? RequestedBy { get; set; }
    public DateTimeOffset? RequestedAt { get; set; }
    
    public Guid? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    
    public Guid? DispatchedBy { get; set; }
    public DateTimeOffset? DispatchedAt { get; set; }
    
    public Guid? ReceivedBy { get; set; }
    public DateTimeOffset? ReceivedAt { get; set; }
    
    public string? Reason { get; set; }
    public string? Notes { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public long Version { get; set; } = 1;

    public ICollection<StockTransferItem> Items { get; set; } = new List<StockTransferItem>();
}
