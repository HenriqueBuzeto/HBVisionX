using System;
using OticaSaas.Domain.Entities.Enums.OS;

namespace OticaSaas.Domain.Entities;

public class ServiceOrderFrame
{
    public FrameSource Source { get; private set; }
    
    public Guid? ProductId { get; private set; }
    public Product? Product { get; private set; }

    public Guid? ProductVariantId { get; private set; }
    public ProductVariant? ProductVariant { get; private set; }
    
    // Snapshots obrigatórios, preservados mesmo se o produto for deletado
    public string? Brand { get; private set; }
    public string? Model { get; private set; }
    public string? Reference { get; private set; }
    public string? Sku { get; private set; }
    public string? Color { get; private set; }
    public string? Material { get; private set; }
    public string? Shape { get; private set; }
    
    // Medidas dimensionais
    public decimal? MeasureA { get; private set; }
    public decimal? MeasureB { get; private set; }
    public decimal? Dbl { get; private set; }
    public decimal? Ed { get; private set; }
    public decimal? TempleLength { get; private set; }

    protected ServiceOrderFrame() { }

    public ServiceOrderFrame(
        FrameSource source,
        Guid? productId,
        Guid? productVariantId,
        string? brand,
        string? model,
        string? reference,
        string? sku,
        string? color,
        string? material,
        string? shape,
        decimal? measureA,
        decimal? measureB,
        decimal? dbl,
        decimal? ed,
        decimal? templeLength)
    {
        if (source == FrameSource.CATALOG && productId == null)
            throw new ArgumentException("ProductId is required when FrameSource is CATALOG");

        ValidateMeasure(measureA, nameof(measureA));
        ValidateMeasure(measureB, nameof(measureB));
        ValidateMeasure(dbl, nameof(dbl));
        ValidateMeasure(ed, nameof(ed));
        ValidateMeasure(templeLength, nameof(templeLength));

        Source = source;
        ProductId = productId;
        ProductVariantId = productVariantId;
        Brand = brand;
        Model = model;
        Reference = reference;
        Sku = sku;
        Color = color;
        Material = material;
        Shape = shape;
        MeasureA = measureA;
        MeasureB = measureB;
        Dbl = dbl;
        Ed = ed;
        TempleLength = templeLength;
    }

    private void ValidateMeasure(decimal? value, string name)
    {
        if (value.HasValue && value.Value <= 0)
            throw new ArgumentException($"{name} must be greater than zero");
    }
}
