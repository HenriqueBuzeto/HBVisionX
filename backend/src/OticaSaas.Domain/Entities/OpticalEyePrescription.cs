using System;
using OticaSaas.Domain.Entities.Enums.OS;

namespace OticaSaas.Domain.Entities;

public class OpticalEyePrescription
{
    public decimal Sphere { get; private set; }
    public decimal Cylinder { get; private set; }
    public int? Axis { get; private set; }
    public decimal Addition { get; private set; }
    
    public decimal? PrismHorizontal { get; private set; }
    public PrismHorizontalBase? PrismHorizontalBase { get; private set; }
    
    public decimal? PrismVertical { get; private set; }
    public PrismVerticalBase? PrismVerticalBase { get; private set; }

    protected OpticalEyePrescription() { } // EF Core

    public OpticalEyePrescription(
        decimal sphere, 
        decimal cylinder, 
        int? axis, 
        decimal addition, 
        decimal? prismHorizontal = null, 
        PrismHorizontalBase? prismHorizontalBase = null,
        decimal? prismVertical = null,
        PrismVerticalBase? prismVerticalBase = null)
    {
        SetValues(sphere, cylinder, axis, addition, prismHorizontal, prismHorizontalBase, prismVertical, prismVerticalBase);
    }

    public void Update(
        decimal sphere, 
        decimal cylinder, 
        int? axis, 
        decimal addition, 
        decimal? prismHorizontal = null, 
        PrismHorizontalBase? prismHorizontalBase = null,
        decimal? prismVertical = null,
        PrismVerticalBase? prismVerticalBase = null)
    {
        SetValues(sphere, cylinder, axis, addition, prismHorizontal, prismHorizontalBase, prismVertical, prismVerticalBase);
    }

    private void SetValues(
        decimal sphere, 
        decimal cylinder, 
        int? axis, 
        decimal addition, 
        decimal? prismHorizontal, 
        PrismHorizontalBase? prismHorizontalBase,
        decimal? prismVertical,
        PrismVerticalBase? prismVerticalBase)
    {
        if (sphere % 0.25m != 0) throw new ArgumentException("Sphere must be in 0.25 steps");
        if (cylinder % 0.25m != 0) throw new ArgumentException("Cylinder must be in 0.25 steps");
        if (addition % 0.25m != 0) throw new ArgumentException("Addition must be in 0.25 steps");

        if (sphere < -25m || sphere > 25m) throw new ArgumentException("Sphere out of reasonable bounds");
        if (cylinder < -15m || cylinder > 15m) throw new ArgumentException("Cylinder out of reasonable bounds");
        if (addition < 0 || addition > 5m) throw new ArgumentException("Addition out of bounds");

        if (cylinder != 0)
        {
            if (!axis.HasValue || axis < 1 || axis > 180)
                throw new ArgumentException("Axis must be between 1 and 180 when Cylinder is not zero");
        }
        else
        {
            if (axis != null)
                throw new ArgumentException("Axis must be null when Cylinder is zero");
        }

        if (prismHorizontal.HasValue && prismHorizontal.Value < 0) throw new ArgumentException("PrismHorizontal cannot be negative");
        if (prismVertical.HasValue && prismVertical.Value < 0) throw new ArgumentException("PrismVertical cannot be negative");

        if (prismHorizontal.HasValue && prismHorizontal.Value > 0)
        {
            if (prismHorizontalBase == null) throw new ArgumentException("PrismHorizontalBase is required");
        }
        else
        {
            if (prismHorizontalBase != null) throw new ArgumentException("PrismHorizontalBase must be null if value is 0 or null");
        }

        if (prismVertical.HasValue && prismVertical.Value > 0)
        {
            if (prismVerticalBase == null) throw new ArgumentException("PrismVerticalBase is required");
        }
        else
        {
            if (prismVerticalBase != null) throw new ArgumentException("PrismVerticalBase must be null if value is 0 or null");
        }

        Sphere = sphere;
        Cylinder = cylinder;
        Axis = axis;
        Addition = addition;
        PrismHorizontal = prismHorizontal;
        PrismHorizontalBase = prismHorizontalBase;
        PrismVertical = prismVertical;
        PrismVerticalBase = prismVerticalBase;
    }
}
