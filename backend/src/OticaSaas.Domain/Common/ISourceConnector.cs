using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Domain.Common;

public record CanonicalSourceColumn(
    string Name,
    string DataType,
    bool Nullable,
    bool IsPrimaryKey,
    bool IsForeignKey,
    string? ReferencedTable = null,
    int? DistinctValuesCount = null,
    double? NullValuesPercentage = null);

public record CanonicalSourceTable(
    string Name,
    long? EstimatedRowCount,
    List<CanonicalSourceColumn> Columns,
    List<Dictionary<string, object>> SampleData);

public record CanonicalSourceSchema(
    string SourceType,
    List<CanonicalSourceTable> Tables);

public interface ISourceConnectionTester
{
    Task<bool> TestConnectionAsync(
        string connectionString,
        CancellationToken cancellationToken);
}

public interface ISourceSchemaInspector
{
    Task<CanonicalSourceSchema> InspectSchemaAsync(
        string connectionString,
        CancellationToken cancellationToken);
}

public interface ISourceDataReader
{
    IAsyncEnumerable<Dictionary<string, object>> ReadDataAsync(
        string connectionString,
        string tableName,
        int batchSize,
        CancellationToken cancellationToken);
}
