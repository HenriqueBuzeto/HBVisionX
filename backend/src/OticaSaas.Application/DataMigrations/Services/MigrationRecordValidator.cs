using System.Collections.Generic;
using OticaSaas.Application.DataMigrations.Abstractions;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class MigrationRecordValidator : IMigrationRecordValidator
{
    public RecordValidationResult Validate(TransformedMigrationRecord record, TargetEntityDefinition target)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        foreach (var reqField in target.RequiredFields)
        {
            if (!record.Fields.TryGetValue(reqField, out var value) || value == null || string.IsNullOrWhiteSpace(value.ToString()))
            {
                errors.Add($"Campo obrigatório '{reqField}' está ausente ou vazio.");
            }
        }

        return new RecordValidationResult(errors.Count == 0, errors, warnings);
    }
}
