using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Discovery.Abstractions;

public record DiscoveredColumn(
    string ColumnName,
    string DataType,
    bool IsNullable,
    bool IsPrimaryKey,
    bool IsUnique,
    int? MaxLength);

public record DiscoveredForeignKey(
    string ConstraintName,
    string ColumnName,
    string ReferencedTableSchema,
    string ReferencedTableName,
    string ReferencedColumnName);

public record DiscoveredTable(
    string SchemaName,
    string TableName,
    long EstimatedRowCount,
    List<DiscoveredColumn> Columns,
    List<DiscoveredForeignKey> ForeignKeys);

public interface ILegacySchemaDiscoveryService
{
    Task<List<DiscoveredTable>> DiscoverSchemaAsync(
        string connectionString,
        CancellationToken cancellationToken);
}
