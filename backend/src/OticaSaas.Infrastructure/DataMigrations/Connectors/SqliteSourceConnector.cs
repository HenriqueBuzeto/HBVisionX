using System;
using System.Collections.Generic;
using System.Data;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using OticaSaas.Domain.Common;

namespace OticaSaas.Infrastructure.DataMigrations.Connectors;

public sealed class SqliteSourceConnector : ISourceConnectionTester, ISourceSchemaInspector, ISourceDataReader
{
    public async Task<bool> TestConnectionAsync(string connectionString, CancellationToken cancellationToken)
    {
        try
        {
            using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            return connection.State == ConnectionState.Open;
        }
        catch
        {
            return false;
        }
    }

    public async Task<CanonicalSourceSchema> InspectSchemaAsync(string connectionString, CancellationToken cancellationToken)
    {
        using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var tables = new List<CanonicalSourceTable>();

        // Query tables list in sqlite
        using var cmd = new SqliteCommand("SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%';", connection);
        using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

        var tableNames = new List<string>();
        while (await reader.ReadAsync(cancellationToken))
        {
            tableNames.Add(reader.GetString(0));
        }

        foreach (var tableName in tableNames)
        {
            var columns = new List<CanonicalSourceColumn>();

            // Inspect columns info
            using var colCmd = new SqliteCommand($"PRAGMA table_info(\"{tableName}\");", connection);
            using var colReader = await colCmd.ExecuteReaderAsync(cancellationToken);

            while (await colReader.ReadAsync(cancellationToken))
            {
                var colName = colReader.GetString(1);
                var dataType = colReader.GetString(2);
                var notNull = colReader.GetInt32(3) == 1;
                var isPk = colReader.GetInt32(5) == 1;

                columns.Add(new CanonicalSourceColumn(
                    Name: colName,
                    DataType: dataType,
                    Nullable: !notNull,
                    IsPrimaryKey: isPk,
                    IsForeignKey: false // Simple sqlite detection
                ));
            }

            // Simple row count estimation
            using var countCmd = new SqliteCommand($"SELECT COUNT(*) FROM \"{tableName}\";", connection);
            long rowCount = Convert.ToInt64(await countCmd.ExecuteScalarAsync(cancellationToken));

            // Sample data limit to 5 records
            var sampleData = new List<Dictionary<string, object>>();
            using var sampleCmd = new SqliteCommand($"SELECT * FROM \"{tableName}\" LIMIT 5;", connection);
            using var sampleReader = await sampleCmd.ExecuteReaderAsync(cancellationToken);
            while (await sampleReader.ReadAsync(cancellationToken))
            {
                var row = new Dictionary<string, object>();
                for (int i = 0; i < sampleReader.FieldCount; i++)
                {
                    row[sampleReader.GetName(i)] = sampleReader.GetValue(i);
                }
                sampleData.Add(row);
            }

            tables.Add(new CanonicalSourceTable(tableName, rowCount, columns, sampleData));
        }

        return new CanonicalSourceSchema("SQLite", tables);
    }

    public async IAsyncEnumerable<Dictionary<string, object>> ReadDataAsync(
        string connectionString,
        string tableName,
        int batchSize,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        using var cmd = new SqliteCommand($"SELECT * FROM \"{tableName}\";", connection);
        using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] = reader.GetValue(i);
            }
            yield return row;
        }
    }
}
