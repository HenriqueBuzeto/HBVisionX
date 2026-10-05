using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalProductAggregate
{
    public CanonicalProduct Product { get; init; } = new();
    public IReadOnlyList<CanonicalProductVariant> Variants { get; init; } = Array.Empty<CanonicalProductVariant>();
    public IReadOnlyList<CanonicalProductPrice> Prices { get; init; } = Array.Empty<CanonicalProductPrice>();
    public IReadOnlyList<CanonicalProductCost> Costs { get; init; } = Array.Empty<CanonicalProductCost>();
    public IReadOnlyList<CanonicalProductLot> Lots { get; init; } = Array.Empty<CanonicalProductLot>();
    public IReadOnlyList<CanonicalStockBalance> StockBalances { get; init; } = Array.Empty<CanonicalStockBalance>();
    public IReadOnlyList<CanonicalInventoryMovement> InventoryMovements { get; init; } = Array.Empty<CanonicalInventoryMovement>();
    public CanonicalProductOpticalAttributes OpticalAttributes { get; init; } = new();
    public IReadOnlyList<CanonicalProductMedia> Media { get; init; } = Array.Empty<CanonicalProductMedia>();
    public IReadOnlyList<CanonicalProductCommercialRule> CommercialRules { get; init; } = Array.Empty<CanonicalProductCommercialRule>();
    public IReadOnlyList<CanonicalUnmappedAttribute> UnmappedAttributes { get; init; } = Array.Empty<CanonicalUnmappedAttribute>();
    public IReadOnlyList<CanonicalFieldProvenance> Provenance { get; init; } = Array.Empty<CanonicalFieldProvenance>();
}
