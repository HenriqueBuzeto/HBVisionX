using System;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalStockBalance
{
    public string BranchSourcePrimaryKey { get; init; } = string.Empty;
    public decimal OnHand { get; init; }
    public decimal Reserved { get; init; }
    public decimal Available { get; init; }
}
