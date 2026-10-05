using System;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalProductCost
{
    public decimal Amount { get; init; }
    public string? BranchSourcePrimaryKey { get; init; }
    public DateTime? CalculatedAt { get; init; }
}
