using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace OticaSaas.Application.Services.Admin;

public sealed class TargetSchemaIntrospectionService
{
    private readonly IConfiguration _configuration;

    public TargetSchemaIntrospectionService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<List<TargetTableDto>> IntrospectSchemaAsync(CancellationToken cancellationToken)
    {
        var tables = new List<TargetTableDto>();

        var connectionString = _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection connection string not found.");

        using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        // 1. Get Tables
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
                SELECT table_name, table_schema 
                FROM information_schema.tables 
                WHERE table_schema = 'public' AND table_type = 'BASE TABLE'
                ORDER BY table_name;";

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var tableName = reader.GetString(0);
                var schema = reader.GetString(1);
                tables.Add(new TargetTableDto
                {
                    TableName = tableName,
                    SchemaName = schema,
                    Criticism = GetTableCriticism(tableName),
                    Category = GetTableCategory(tableName)
                });
            }
        }

        // 2. Get Columns details
        foreach (var t in tables)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT column_name, data_type, is_nullable
                FROM information_schema.columns
                WHERE table_schema = @schema AND table_name = @table
                ORDER BY ordinal_position;";
            
            cmd.Parameters.AddWithValue("schema", t.SchemaName);
            cmd.Parameters.AddWithValue("table", t.TableName);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                t.Columns.Add(new TargetColumnDto
                {
                    ColumnName = reader.GetString(0),
                    DataType = reader.GetString(1),
                    IsNullable = reader.GetString(2).Equals("YES", StringComparison.OrdinalIgnoreCase)
                });
            }
        }

        // 3. Get Primary Keys
        foreach (var t in tables)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT kcu.column_name
                FROM information_schema.table_constraints tc
                JOIN information_schema.key_column_usage kcu ON tc.constraint_name = kcu.constraint_name
                WHERE tc.constraint_type = 'PRIMARY KEY' 
                  AND tc.table_schema = @schema 
                  AND tc.table_name = @table;";
            
            cmd.Parameters.AddWithValue("schema", t.SchemaName);
            cmd.Parameters.AddWithValue("table", t.TableName);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var pkCol = reader.GetString(0);
                var col = t.Columns.FirstOrDefault(c => c.ColumnName == pkCol);
                if (col != null) col.IsPrimaryKey = true;
            }
        }

        // 4. Get Foreign Keys
        foreach (var t in tables)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT kcu.column_name, ccu.table_name AS foreign_table_name, ccu.column_name AS foreign_column_name
                FROM information_schema.table_constraints tc
                JOIN information_schema.key_column_usage kcu ON tc.constraint_name = kcu.constraint_name
                JOIN information_schema.constraint_column_usage ccu ON ccu.constraint_name = tc.constraint_name
                WHERE tc.constraint_type = 'FOREIGN KEY'
                  AND tc.table_schema = @schema
                  AND tc.table_name = @table;";

            cmd.Parameters.AddWithValue("schema", t.SchemaName);
            cmd.Parameters.AddWithValue("table", t.TableName);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var colName = reader.GetString(0);
                var foreignTable = reader.GetString(1);
                var foreignCol = reader.GetString(2);

                var col = t.Columns.FirstOrDefault(c => c.ColumnName == colName);
                if (col != null)
                {
                    col.IsForeignKey = true;
                    col.ForeignTable = foreignTable;
                    col.ForeignColumn = foreignCol;
                }
            }
        }

        // 5. Get Triggers
        foreach (var t in tables)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT tgname 
                FROM pg_trigger 
                JOIN pg_class ON pg_class.oid = tgrelid
                JOIN pg_namespace ON pg_namespace.oid = relnamespace
                WHERE nspname = @schema AND relname = @table AND tgisinternal = false;";

            cmd.Parameters.AddWithValue("schema", t.SchemaName);
            cmd.Parameters.AddWithValue("table", t.TableName);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                t.Triggers.Add(reader.GetString(0));
            }
        }

        // 6. Get Indexes
        foreach (var t in tables)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT indexname 
                FROM pg_indexes 
                WHERE schemaname = @schema AND tablename = @table;";

            cmd.Parameters.AddWithValue("schema", t.SchemaName);
            cmd.Parameters.AddWithValue("table", t.TableName);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                t.Indexes.Add(reader.GetString(0));
            }
        }

        return tables;
    }

    private string GetTableCriticism(string tableName)
    {
        var criticalTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "tenants", "users", "permissions", "roles", "internal_admin_users",
            "tenant_financial_ledgers", "subscription_invoices", "subscription_payments",
            "audit_logs", "internal_admin_audit_logs", "outbox_messages", "feature_flags",
            "migrations", "backups", "backup_histories", "migration_jobs", "migration_projects",
            "migration_table_mappings", "migration_quarantine_records", "migration_rollback_points"
        };

        return criticalTables.Contains(tableName) ? "critical" : "normal";
    }

    private string GetTableCategory(string tableName)
    {
        var name = tableName.ToLowerInvariant();
        if (name.Contains("customer") || name.Contains("client")) return "Clientes";
        if (name.Contains("product") || name.Contains("item")) return "Produtos";
        if (name.Contains("sale") || name.Contains("order")) return "Vendas";
        if (name.Contains("finance") || name.Contains("ledger") || name.Contains("payment") || name.Contains("receivable") || name.Contains("payable")) return "Financeiro";
        if (name.Contains("tenant") || name.Contains("branch")) return "Empresa";
        if (name.Contains("permission") || name.Contains("role") || name.Contains("user")) return "Segurança";
        if (name.Contains("audit") || name.Contains("log")) return "Auditoria";
        return "Geral";
    }
}

public sealed class TargetTableDto
{
    public string TableName { get; set; } = string.Empty;
    public string SchemaName { get; set; } = string.Empty;
    public string Criticism { get; set; } = "normal"; // normal, critical
    public string Category { get; set; } = "Geral";
    public List<TargetColumnDto> Columns { get; set; } = new();
    public List<string> Triggers { get; set; } = new();
    public List<string> Indexes { get; set; } = new();
}

public sealed class TargetColumnDto
{
    public string ColumnName { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public bool IsNullable { get; set; }
    public bool IsPrimaryKey { get; set; }
    public bool IsForeignKey { get; set; }
    public string? ForeignTable { get; set; }
    public string? ForeignColumn { get; set; }
}
