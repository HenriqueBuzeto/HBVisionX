using System;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalProductReference
{
    public string SourcePrimaryKey { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? ParentSourcePrimaryKey { get; init; }
}
