using System;

namespace OticaSaas.Domain.Entities;

public class OpticalConditionalItem : AuditableEntity
{
    public Guid OpticalConditionalId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }

    public decimal DeliveredQuantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal ConvertedQuantity { get; set; }
    public decimal DamagedQuantity { get; set; }

    public decimal ReferencePrice { get; set; }
    public decimal? UnitCost { get; set; }

    public string? ReturnInspectionNotes { get; set; }

    public OpticalConditional OpticalConditional { get; set; } = null!;
    public Product Product { get; set; } = null!;
    public ProductVariant? ProductVariant { get; set; }
}
