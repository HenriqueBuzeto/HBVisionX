using System.Collections.Generic;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record TransformedMigrationRecord(
    string SourceTable,
    string SourcePrimaryKey,
    Dictionary<string, object?> Fields);

public record TargetEntityDefinition(
    string EntityName,
    List<string> RequiredFields);

public record RecordValidationResult(
    bool IsValid,
    List<string> Errors,
    List<string> Warnings);

public interface IMigrationRecordValidator
{
    RecordValidationResult Validate(
        TransformedMigrationRecord record,
        TargetEntityDefinition target);
}
