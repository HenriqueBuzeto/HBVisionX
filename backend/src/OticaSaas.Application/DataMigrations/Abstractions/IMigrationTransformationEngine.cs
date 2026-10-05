using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record TransformationDefinition(
    string Name, // Trim, Uppercase, Lowercase, NormalizeCpfCnpj, DefaultValue, etc.
    Dictionary<string, string> Parameters);

public record TransformationContext(
    Guid TenantId,
    Guid JobId);

public record TransformationResult(
    object? Value,
    bool Success,
    string? ErrorMessage);

public interface IMigrationTransformationEngine
{
    TransformationResult Apply(
        TransformationDefinition definition,
        object? sourceValue,
        TransformationContext context);
}
