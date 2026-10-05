using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Npgsql;
using OticaSaas.Application.DataMigrations.Discovery.Abstractions;

namespace OticaSaas.Application.DataMigrations.Discovery.Services;

public sealed class LegacySchemaDiscoveryService : ILegacySchemaDiscoveryService
{
    public async Task<List<DiscoveredTable>> DiscoverSchemaAsync(
        string connectionString,
        CancellationToken cancellationToken)
    {
        var discoveredTables = new List<DiscoveredTable>();

        using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        // 1. Get all base tables
        var tables = new List<(string Schema, string Name)>();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
                SELECT table_schema, table_name 
                FROM information_schema.tables 
                WHERE table_schema NOT IN ('pg_catalog', 'information_schema') 
                  AND table_type = 'BASE TABLE';";
            
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                tables.Add((reader.GetString(0), reader.GetString(1)));
            }
        }

        // 2. Discover columns and foreign keys for each table
        foreach (var t in tables)
        {
            var columns = new List<DiscoveredColumn>();
            var pks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Get Primary Key column names
            using (var cmdPk = conn.CreateCommand())
            {
                cmdPk.CommandText = @"
                    SELECT kcu.column_name
                    FROM information_schema.table_constraints tc
                    JOIN information_schema.key_column_usage kcu 
                      ON tc.constraint_name = kcu.constraint_name 
                     AND tc.table_schema = kcu.table_schema
                    WHERE tc.table_schema = @schema 
                      AND tc.table_name = @table 
                      AND tc.constraint_type = 'PRIMARY KEY';";
                cmdPk.Parameters.AddWithValue("schema", t.Schema);
                cmdPk.Parameters.AddWithValue("table", t.Name);

                using var pkReader = await cmdPk.ExecuteReaderAsync(cancellationToken);
                while (await pkReader.ReadAsync(cancellationToken))
                {
                    pks.Add(pkReader.GetString(0));
                }
            }

            // Get Columns
            using (var cmdCol = conn.CreateCommand())
            {
                cmdCol.CommandText = @"
                    SELECT column_name, data_type, is_nullable, character_maximum_length
                    FROM information_schema.columns
                    WHERE table_schema = @schema AND table_name = @table;";
                cmdCol.Parameters.AddWithValue("schema", t.Schema);
                cmdCol.Parameters.AddWithValue("table", t.Name);

                using var colReader = await cmdCol.ExecuteReaderAsync(cancellationToken);
                while (await colReader.ReadAsync(cancellationToken))
                {
                    var colName = colReader.GetString(0);
                    var dataType = colReader.GetString(1);
                    var isNullable = colReader.GetString(2) == "YES";
                    int? maxLength = colReader.IsDBNull(3) ? null : colReader.GetInt32(3);

                    columns.Add(new DiscoveredColumn(
                        ColumnName: colName,
                        DataType: dataType,
                        IsNullable: isNullable,
                        IsPrimaryKey: pks.Contains(colName),
                        IsUnique: false, // Defaulting for now
                        MaxLength: maxLength
                    ));
                }
            }

            // Get Foreign Keys
            var fks = new List<DiscoveredForeignKey>();
            using (var cmdFk = conn.CreateCommand())
            {
                cmdFk.CommandText = @"
                    SELECT 
                        tc.constraint_name, 
                        kcu.column_name, 
                        ccu.table_schema AS foreign_table_schema, 
                        ccu.table_name AS foreign_table_name, 
                        ccu.column_name AS foreign_column_name 
                    FROM information_schema.table_constraints AS tc 
                    JOIN information_schema.key_column_usage AS kcu 
                      ON tc.constraint_name = kcu.constraint_name 
                     AND tc.table_schema = kcu.table_schema 
                    JOIN information_schema.constraint_column_usage AS ccu 
                      ON ccu.constraint_name = tc.constraint_name 
                    WHERE tc.constraint_type = 'FOREIGN KEY' 
                      AND tc.table_schema = @schema 
                      AND tc.table_name = @table;";
                cmdFk.Parameters.AddWithValue("schema", t.Schema);
                cmdFk.Parameters.AddWithValue("table", t.Name);

                using var fkReader = await cmdFk.ExecuteReaderAsync(cancellationToken);
                while (await fkReader.ReadAsync(cancellationToken))
                {
                    fks.Add(new DiscoveredForeignKey(
                        ConstraintName: fkReader.GetString(0),
                        ColumnName: fkReader.GetString(1),
                        ReferencedTableSchema: fkReader.GetString(2),
                        ReferencedTableName: fkReader.GetString(3),
                        ReferencedColumnName: fkReader.GetString(4)
                    ));
                }
            }

            // Estimate Row Count
            long rowCount = 0;
            using (var cmdCount = conn.CreateCommand())
            {
                cmdCount.CommandText = $"SELECT COUNT(*) FROM \"{t.Schema}\".\"{t.Name}\";";
                try
                {
                    var cntVal = await cmdCount.ExecuteScalarAsync(cancellationToken);
                    if (cntVal != null) rowCount = Convert.ToInt64(cntVal);
                }
                catch
                {
                    // Fallback to pg_class estimate if count fails
                    using var cmdPg = conn.CreateCommand();
                    cmdPg.CommandText = "SELECT reltuples::bigint FROM pg_class WHERE relname = @table;";
                    cmdPg.Parameters.AddWithValue("table", t.Name);
                    var pgVal = await cmdPg.ExecuteScalarAsync(cancellationToken);
                    if (pgVal != null) rowCount = Convert.ToInt64(pgVal);
                }
            }

            discoveredTables.Add(new DiscoveredTable(
                SchemaName: t.Schema,
                TableName: t.Name,
                EstimatedRowCount: rowCount,
                Columns: columns,
                ForeignKeys: fks
            ));
        }

        return discoveredTables;
    }
}
