using System;

namespace OticaSaas.Domain.Entities;

public class InspectedEyeValues
{
    public decimal Sphere { get; private set; }
    public decimal Cylinder { get; private set; }
    public int? Axis { get; private set; }
    public decimal Addition { get; private set; }

    protected InspectedEyeValues() { }

    public InspectedEyeValues(decimal sphere, decimal cylinder, int? axis, decimal addition)
    {
        if (sphere % 0.25m != 0) throw new ArgumentException("Sphere must be in 0.25 steps");
        if (cylinder % 0.25m != 0) throw new ArgumentException("Cylinder must be in 0.25 steps");
        if (addition % 0.25m != 0) throw new ArgumentException("Addition must be in 0.25 steps");

        if (sphere < -25m || sphere > 25m) throw new ArgumentException("Sphere out of reasonable bounds");
        if (cylinder > 0) throw new ArgumentException("Cylinder must be negative or zero");
        if (cylinder < -15m) throw new ArgumentException("Cylinder out of reasonable bounds");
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

        Sphere = sphere;
        Cylinder = cylinder;
        Axis = axis;
        Addition = addition;
    }
}
