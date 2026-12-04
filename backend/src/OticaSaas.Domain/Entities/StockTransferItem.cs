using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class StockTransferItem : AuditableEntity
{
    public Guid StockTransferId { get; set; }
    
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    
    public decimal RequestedQuantity { get; set; }
    public decimal ApprovedQuantity { get; set; }
    public decimal DispatchedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal DamagedQuantity { get; set; }
    public decimal RejectedQuantity { get; set; }

    public decimal? UnitCost { get; set; }

    public StockTransfer StockTransfer { get; set; } = null!;
    public Product Product { get; set; } = null!;
    public ProductVariant? ProductVariant { get; set; }
    public ICollection<StockTransferDiscrepancy> Discrepancies { get; set; } = new List<StockTransferDiscrepancy>();
}
