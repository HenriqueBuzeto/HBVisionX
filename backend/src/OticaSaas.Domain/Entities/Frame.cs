using System;

namespace OticaSaas.Domain.Entities;

public class Frame : AuditableEntity
{
    public Guid ProductId { get; set; }
    public string Model { get; set; } = string.Empty;
    public string? Color { get; set; }
    public string? Material { get; set; }
    public string? Gender { get; set; }
    public string? Shape { get; set; }
    
    // Medidas dimensionais canônicas (mm)
    // EyeSize = MeasureA (Aro A), Bridge = Dbl (Ponte), Temple = TempleLength (Haste)
    public decimal? EyeSize { get; set; }
    public decimal? Bridge { get; set; }
    public decimal? Temple { get; set; }
    public decimal? MeasureB { get; set; }
    public decimal? Ed { get; set; }

    public string? ManufacturerCode { get; set; }
    public string? InternalCode { get; set; }

    // Novas FKs canônicas Master Data (Nullable para migração segura)
    public Guid? ShapeId { get; set; }
    public Guid? GenderId { get; set; }
    public Guid? MountTypeId { get; set; }
    public Guid? PrimaryColorId { get; set; }

    public Product? Product { get; set; }
    public FrameShape? ShapeEntity { get; set; }
    public CatalogGender? GenderEntity { get; set; }
    public FrameMountType? MountType { get; set; }
    public CatalogColor? PrimaryColor { get; set; }

    public ICollection<FrameMaterialAssignment> MaterialAssignments { get; set; } = new List<FrameMaterialAssignment>();
}
