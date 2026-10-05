using System;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalProductPrice
{
    public string PriceType { get; init; } = "standard";
    public decimal Amount { get; init; }
    public string? BranchSourcePrimaryKey { get; init; }
    public string? PriceList { get; init; }
    public DateTime? ValidFrom { get; init; }
    public DateTime? ValidUntil { get; init; }
}
