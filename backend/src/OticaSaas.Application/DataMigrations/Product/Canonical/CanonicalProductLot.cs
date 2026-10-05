using System;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalProductLot
{
    public string SourcePrimaryKey { get; init; } = string.Empty;
    public string LotNumber { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public DateTime? ExpirationDate { get; init; }
    public DateTime? ManufacturingDate { get; init; }
    public string? TrafficGuideNumber { get; init; }
}
