using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalProduct
{
    public string SourceSystem { get; init; } = string.Empty;
    public string SourcePrimaryKey { get; init; } = string.Empty;

    public string? Sku { get; init; }
    public string? Ean { get; init; }
    public string Name { get; init; } = string.Empty;

    public CanonicalProductReference? Brand { get; init; }
    public CanonicalProductReference? Category { get; init; }
    public CanonicalProductReference? Collection { get; init; }

    public decimal? SalePrice { get; init; }
    public decimal? CostPrice { get; init; }

    public string? ProductType { get; init; }
    public bool StockControlled { get; init; }

    public IReadOnlyList<CanonicalStockBalance> StockBalances { get; init; } = Array.Empty<CanonicalStockBalance>();
    public IReadOnlyList<CanonicalProductVariant> Variants { get; init; } = Array.Empty<CanonicalProductVariant>();
    public IReadOnlyDictionary<string, object?> Attributes { get; init; } = new Dictionary<string, object?>();
}
