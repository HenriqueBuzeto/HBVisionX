using System;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalUnmappedAttribute
{
    public string TableName { get; init; } = string.Empty;
    public string ColumnName { get; init; } = string.Empty;
    public string? RawValueString { get; init; }
}
