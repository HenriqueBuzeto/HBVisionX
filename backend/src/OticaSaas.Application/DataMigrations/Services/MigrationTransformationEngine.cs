using System;
using System.Text.RegularExpressions;
using OticaSaas.Application.DataMigrations.Abstractions;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class MigrationTransformationEngine : IMigrationTransformationEngine
{
    public TransformationResult Apply(TransformationDefinition definition, object? sourceValue, TransformationContext context)
    {
        if (definition == null)
        {
            return new TransformationResult(sourceValue, true, null);
        }

        string valStr = sourceValue?.ToString() ?? string.Empty;

        switch (definition.Name.ToLowerInvariant())
        {
            case "trim":
                return new TransformationResult(valStr.Trim(), true, null);

            case "uppercase":
                return new TransformationResult(valStr.ToUpperInvariant(), true, null);

            case "lowercase":
                return new TransformationResult(valStr.ToLowerInvariant(), true, null);

            case "normalizecpfcnpj":
                // Remove non-numeric characters
                string cleaned = Regex.Replace(valStr, @"[^\d]", "");
                return new TransformationResult(cleaned, true, null);

            case "defaultvalue":
                if (string.IsNullOrEmpty(valStr) && definition.Parameters.TryGetValue("defaultValue", out var defVal))
                {
                    return new TransformationResult(defVal, true, null);
                }
                return new TransformationResult(sourceValue, true, null);

            default:
                return new TransformationResult(sourceValue, false, $"Transformação desconhecida: {definition.Name}");
        }
    }
}
