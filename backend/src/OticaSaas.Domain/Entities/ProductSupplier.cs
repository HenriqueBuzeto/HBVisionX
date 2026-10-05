using System;

namespace OticaSaas.Domain.Entities;

public sealed class ProductSupplier : AuditableEntity
{
    public Guid ProductId { get; set; }
    public Guid SupplierId { get; set; }

    public string? SupplierProductCode { get; set; }
    public string? SupplierReference { get; set; }
    public decimal? LastCost { get; set; }
    public int? LeadTimeDays { get; set; }
    public bool IsPreferred { get; set; }
    public string? Notes { get; set; }

    public Product? Product { get; set; }
    public Supplier? Supplier { get; set; }
}
