using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalProductVariant
{
    public string SourcePrimaryKey { get; init; } = string.Empty;
    public string? Sku { get; init; }
    public string? Barcode { get; init; }
    public string? Color { get; init; }
    public string? Size { get; init; }
    public decimal? Price { get; init; }
    public decimal? Cost { get; init; }

    public IReadOnlyList<CanonicalStockBalance> StockBalances { get; init; } = Array.Empty<CanonicalStockBalance>();
    public IReadOnlyDictionary<string, object?> Attributes { get; init; } = new Dictionary<string, object?>();
}
