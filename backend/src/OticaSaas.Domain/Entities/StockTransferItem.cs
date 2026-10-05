using System;

namespace OticaSaas.Domain.Entities;

public class StockTransferItem
{
    public Guid Id { get; set; }
    public Guid StockTransferId { get; set; }
    
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    
    public decimal RequestedQuantity { get; set; }
    public decimal ApprovedQuantity { get; set; }
    public decimal DispatchedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal RejectedQuantity { get; set; }

    public StockTransfer StockTransfer { get; set; } = null!;
}
