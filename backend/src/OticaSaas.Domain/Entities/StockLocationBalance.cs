using System;

namespace OticaSaas.Domain.Entities;

public class StockLocationBalance : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }

    public decimal PhysicalQty { get; set; }
    public decimal BlockedQty { get; set; }

    public Warehouse? Warehouse { get; set; }
    public Product? Product { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}
