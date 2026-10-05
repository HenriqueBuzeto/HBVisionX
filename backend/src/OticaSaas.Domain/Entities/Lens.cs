using System;

namespace OticaSaas.Domain.Entities;

public class Lens : AuditableEntity
{
    public Guid ProductId { get; set; }
    public string Manufacturer { get; set; } = string.Empty;
    public string? Line { get; set; }
    public string? LensType { get; set; }
    public decimal? Index { get; set; }
    public string? Material { get; set; }
    public bool BlueLight { get; set; }
    public bool Photosensitive { get; set; }
    public bool Polarized { get; set; }
    public bool AntiReflective { get; set; }
    public int? WarrantyMonths { get; set; }

    // Novas FKs canônicas Master Data (Nullable para migração segura)
    public Guid? ManufacturerId { get; set; }
    public Guid? LineId { get; set; }
    public Guid? DesignId { get; set; }
    public Guid? MaterialId { get; set; }
    public Guid? RefractiveIndexId { get; set; }

    public Product? Product { get; set; }
    public LensManufacturer? ManufacturerEntity { get; set; }
    public LensLine? LineEntity { get; set; }
    public LensDesign? DesignEntity { get; set; }
    public LensMaterial? MaterialEntity { get; set; }
    public LensRefractiveIndex? RefractiveIndex { get; set; }

    public ICollection<LensTreatmentAssignment> TreatmentAssignments { get; set; } = new List<LensTreatmentAssignment>();
}
