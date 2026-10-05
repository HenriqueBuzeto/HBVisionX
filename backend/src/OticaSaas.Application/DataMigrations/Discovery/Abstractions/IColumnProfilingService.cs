using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Discovery.Abstractions;

public record ColumnProfile(
    string ColumnName,
    double NullPercentage,
    long DistinctCount,
    string? MinValue,
    string? MaxValue,
    double AverageLength,
    string PatternClassification, // e.g., "CPF", "CNPJ", "Phone", "Email", "Date", "Unknown"
    bool ContainsSensitiveData);

public interface IColumnProfilingService
{
    Task<List<ColumnProfile>> ProfileTableAsync(
        string connectionString,
        string schemaName,
        string tableName,
        List<DiscoveredColumn> columns,
        CancellationToken cancellationToken);
}
