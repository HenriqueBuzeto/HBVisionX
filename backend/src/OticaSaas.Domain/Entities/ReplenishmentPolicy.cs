using System;

namespace OticaSaas.Domain.Entities;

public class ReplenishmentPolicy : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public Guid? PreferredSupplierId { get; set; }

    /// <summary>
    /// MANUAL, MIN_MAX, REORDER_POINT, ON_DEMAND
    /// </summary>
    public string Method { get; set; } = "MIN_MAX";

    public decimal MinimumStock { get; set; }
    public decimal MaximumStock { get; set; }
    public decimal SafetyStock { get; set; }
    public decimal ReorderPoint { get; set; }

    public int LeadTimeDays { get; set; } = 7;
    public int ReviewPeriodDays { get; set; } = 30;

    public decimal MinLotSize { get; set; } = 1;
    public decimal MultipleLotSize { get; set; } = 1;

    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }
    public int Version { get; set; } = 1;

    public Branch? Branch { get; set; }
    public Warehouse? Warehouse { get; set; }
    public Product? Product { get; set; }
    public ProductVariant? ProductVariant { get; set; }
    public Supplier? PreferredSupplier { get; set; }
}
