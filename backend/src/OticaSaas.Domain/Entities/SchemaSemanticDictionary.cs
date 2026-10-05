using System;

namespace OticaSaas.Domain.Entities;

public sealed class SchemaSemanticDictionary : BaseEntity
{
    public string LegacyTerm { get; set; } = string.Empty;
    public string StandardTerm { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string SynonymsJson { get; set; } = "[]";
}
