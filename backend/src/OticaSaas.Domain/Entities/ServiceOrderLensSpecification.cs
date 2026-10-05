using System;
using OticaSaas.Domain.Entities.Enums.OS;

namespace OticaSaas.Domain.Entities;

public class ServiceOrderLensSpecification : BaseEntity
{
    public Guid OpticalServiceOrderId { get; private set; }
    
    public LensEye Eye { get; private set; }
    
    public Guid? ProductId { get; private set; }
    public Product? Product { get; private set; }

    public Guid? ProductVariantId { get; private set; }
    public ProductVariant? ProductVariant { get; private set; }
    
    public string Description { get; private set; } = string.Empty;
    public string Manufacturer { get; private set; } = string.Empty;
    public string Line { get; private set; } = string.Empty;
    public string Design { get; private set; } = string.Empty;
    public string VisionType { get; private set; } = string.Empty;
    public string Material { get; private set; } = string.Empty;
    public string RefractiveIndex { get; private set; } = string.Empty;
    public string Treatment { get; private set; } = string.Empty;
    public bool Photochromic { get; private set; }
    public string PhotochromicTechnology { get; private set; } = string.Empty;
    public bool Polarized { get; private set; }
    public string Color { get; private set; } = string.Empty;
    public decimal? Diameter { get; private set; }
    public string Notes { get; private set; } = string.Empty;

    protected ServiceOrderLensSpecification() { }

    public ServiceOrderLensSpecification(
        Guid opticalServiceOrderId,
        LensEye eye,
        Guid? productId,
        Guid? productVariantId,
        string description,
        string manufacturer,
        string line,
        string design,
        string visionType,
        string material,
        string refractiveIndex,
        string treatment,
        bool photochromic,
        string photochromicTechnology,
        bool polarized,
        string color,
        decimal? diameter,
        string notes)
    {
        OpticalServiceOrderId = opticalServiceOrderId;
        Eye = eye;
        ProductId = productId;
        ProductVariantId = productVariantId;
        Description = description ?? string.Empty;
        Manufacturer = manufacturer ?? string.Empty;
        Line = line ?? string.Empty;
        Design = design ?? string.Empty;
        VisionType = visionType ?? string.Empty;
        Material = material ?? string.Empty;
        RefractiveIndex = refractiveIndex ?? string.Empty;
        Treatment = treatment ?? string.Empty;
        Photochromic = photochromic;
        PhotochromicTechnology = photochromicTechnology ?? string.Empty;
        Polarized = polarized;
        Color = color ?? string.Empty;
        Diameter = diameter;
        Notes = notes ?? string.Empty;
    }
}
