using System;

namespace OticaSaas.Domain.Entities;

public class LensManufacturer : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string? Code { get; set; }
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
}

public class LensLine : AuditableEntity
{
    public Guid ManufacturerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string? Code { get; set; }
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;

    public LensManufacturer? Manufacturer { get; set; }
}

public class LensDesign : AuditableEntity
{
    public string Name { get; set; } = string.Empty; // Visao Simples, Multifocal, Bifocal, Ocupacional
    public string NormalizedName { get; set; } = string.Empty;
    public string? Code { get; set; }
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
}

public class LensMaterial : AuditableEntity
{
    public string Name { get; set; } = string.Empty; // Resina CR-39, Policarbonato, Trivex, Resina 1.67
    public string NormalizedName { get; set; } = string.Empty;
    public decimal? DefaultIndex { get; set; }
    public decimal? AbbeValue { get; set; }
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
}

public class LensRefractiveIndex : AuditableEntity
{
    public decimal Value { get; set; } // 1.50, 1.56, 1.59, 1.60, 1.67, 1.74
    public string Label { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
}

public class LensTreatment : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string Category { get; set; } = "ANTI_REFLECTIVE"; // ANTI_REFLECTIVE, BLUE_FILTER, PHOTOSENSITIVE, POLARIZED, UV_PROTECTION, TINTING
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
}

public class LensTreatmentAssignment : TenantEntity
{
    public Guid LensId { get; set; } // FK para Lens (ProductId)
    public Guid TreatmentId { get; set; }

    public Lens? Lens { get; set; }
    public LensTreatment? Treatment { get; set; }
}
