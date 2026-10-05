using System;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalProductCommercialRule
{
    public string RuleName { get; init; } = string.Empty;
    public decimal Value { get; init; }
    public string RuleType { get; init; } = "commission"; // commission, discount_limit, markup
}
