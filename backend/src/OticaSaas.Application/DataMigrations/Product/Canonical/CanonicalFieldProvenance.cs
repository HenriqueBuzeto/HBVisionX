using System;

namespace OticaSaas.Application.DataMigrations.Product.Canonical;

public sealed class CanonicalFieldProvenance
{
    public string SourceTable { get; init; } = string.Empty;
    public string SourceColumn { get; init; } = string.Empty;
    public string SourcePrimaryKey { get; init; } = string.Empty;
    public string TransformationApplied { get; init; } = "Direct";
}
