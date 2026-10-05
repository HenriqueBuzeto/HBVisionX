using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record TableMappingSaveRequest(
    string SourceTableName,
    string TargetTableName,
    string Status, // suggested, validated, rejected, ignored
    List<ColumnMappingSaveRequest> Columns);

public record ColumnMappingSaveRequest(
    string SourceColumnName,
    string TargetColumnName,
    string Status, // suggested, validated, rejected
    string? TransformationRule);

public interface IMigrationMappingService
{
    Task SaveManualMappingsAsync(
        Guid jobId,
        Guid tenantId,
        Guid userId,
        List<TableMappingSaveRequest> mappings,
        CancellationToken cancellationToken);
}
