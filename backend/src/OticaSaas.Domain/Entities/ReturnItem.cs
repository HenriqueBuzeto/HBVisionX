using System;

namespace OticaSaas.Domain.Entities;

public class ReturnItem : AuditableEntity
{
    public Guid ReturnId { get; set; }
    public Guid OriginalSaleItemId { get; set; }
    
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    
    public string ProductNameSnapshot { get; set; } = string.Empty;
    
    public decimal Quantity { get; set; }
    public decimal UnitPriceSnapshot { get; set; }
    public decimal RefundAmount { get; set; }
    public decimal? HistoricalUnitCost { get; set; }
    public decimal? HistoricalTotalCost { get; set; }
    
    public string InventoryDisposition { get; set; } = Constants.InventoryDisposition.Restock;
    
    public Return? Return { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public Guid SellerId { get; set; }

    public SaleItem? OriginalSaleItem { get; set; }
}
