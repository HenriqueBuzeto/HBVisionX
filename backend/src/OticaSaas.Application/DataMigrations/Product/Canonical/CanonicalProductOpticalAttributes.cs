using System;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalProductOpticalAttributes
{
    public string? Model { get; init; }
    public string? Caliber { get; init; }
    public string? FrameColor { get; init; }
    public string? FrameMaterial { get; init; }
    public string? FrameShape { get; init; }
    public string? EyeSize { get; init; }
    public string? BridgeSize { get; init; }
    public string? TempleLength { get; init; }
    public string? Gender { get; init; }
    public bool SubjectToPrescription { get; init; }
}
