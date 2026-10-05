using System;

namespace OticaSaas.Domain.Entities;

public class FrameMaterial : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string? Code { get; set; }
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
}

public class CatalogColor : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string? HexCode { get; set; }
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
}

public class FrameShape : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string? Code { get; set; }
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
}

public class CatalogGender : AuditableEntity
{
    public string Name { get; set; } = string.Empty; // Feminino, Masculino, Unissex
    public string Code { get; set; } = string.Empty; // FEM, MASC, UNI
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
}

public class FrameMountType : AuditableEntity
{
    public string Name { get; set; } = string.Empty; // Aro Fechado, Meio Aro, Tres Pecas
    public string NormalizedName { get; set; } = string.Empty;
    public string? Code { get; set; }
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
}

public class FrameMaterialAssignment : TenantEntity
{
    public Guid FrameId { get; set; } // FK para Frame (ProductId)
    public Guid MaterialId { get; set; }
    public bool IsMain { get; set; } = true;

    public Frame? Frame { get; set; }
    public FrameMaterial? Material { get; set; }
}
