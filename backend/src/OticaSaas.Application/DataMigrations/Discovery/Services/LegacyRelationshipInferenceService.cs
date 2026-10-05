using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Npgsql;
using OticaSaas.Application.DataMigrations.Discovery.Abstractions;

namespace OticaSaas.Application.DataMigrations.Discovery.Services;

public sealed class LegacyRelationshipInferenceService : ILegacyRelationshipInferenceService
{
    public async Task<List<InferredRelationship>> InferRelationshipsAsync(
        string connectionString,
        List<DiscoveredTable> tables,
        Dictionary<string, List<ColumnProfile>> profiles,
        CancellationToken cancellationToken)
    {
        var inferred = new List<InferredRelationship>();

        using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        // 1. First capture physical foreign keys as relationship entities
        foreach (var table in tables)
        {
            foreach (var fk in table.ForeignKeys)
            {
                inferred.Add(new InferredRelationship(
                    SourceTable: $"{table.SchemaName}.{table.TableName}",
                    SourceColumn: fk.ColumnName,
                    TargetTable: $"{fk.ReferencedTableSchema}.{fk.ReferencedTableName}",
                    TargetColumn: fk.ReferencedColumnName,
                    RelationshipType: "PhysicalForeignKey",
                    Confidence: 1.0m,
                    Evidences: new List<string> { "DB Physical Foreign Key constraint" },
                    Cardinality: "many-to-one",
                    CoveragePercentage: 100.0 // Physical FK enforces 100% unless nullable
                ));
            }
        }

        // 2. Infer implicit relationships (no physical constraint)
        // Optimization: avoid combinatory explosion by filtering pairs by type and name match
        for (int i = 0; i < tables.Count; i++)
        {
            var srcTable = tables[i];
            var srcFullName = $"{srcTable.SchemaName}.{srcTable.TableName}";

            foreach (var srcCol in srcTable.Columns)
            {
                // Skip if it's already a physical foreign key source
                if (srcTable.ForeignKeys.Any(fk => fk.ColumnName.Equals(srcCol.ColumnName, StringComparison.OrdinalIgnoreCase)))
                    continue;

                var srcColLower = srcCol.ColumnName.ToLowerInvariant();

                // Look for fields that look like references: "codxxx", "xxx_id", "id_xxx", "codigo_xxx"
                bool isRefName = srcColLower.StartsWith("cod") || 
                                 srcColLower.EndsWith("_id") || 
                                 srcColLower.StartsWith("id_") || 
                                 srcColLower.Contains("codigo");

                if (!isRefName) continue;

                // Match with candidate target tables
                for (int j = 0; j < tables.Count; j++)
                {
                    if (i == j) continue; // Skip same table

                    var targetTable = tables[j];
                    var targetFullName = $"{targetTable.SchemaName}.{targetTable.TableName}";

                    // Find columns in target table that are Primary Keys or unique ids
                    var pks = targetTable.Columns.Where(c => c.IsPrimaryKey || c.ColumnName.Equals("id", StringComparison.OrdinalIgnoreCase) || c.ColumnName.Equals("codigo", StringComparison.OrdinalIgnoreCase)).ToList();

                    foreach (var targetCol in pks)
                    {
                        // Check type compatibility
                        if (!AreTypesCompatible(srcCol.DataType, targetCol.DataType))
                            continue;

                        // Check name semantic similarity
                        var cleanSrc = CleanColumnName(srcCol.ColumnName);
                        var cleanTargetTable = CleanTableName(targetTable.TableName);

                        if (string.IsNullOrWhiteSpace(cleanSrc) || string.IsNullOrWhiteSpace(cleanTargetTable))
                            continue;

                        // E.g. "codmarca" or "marca_id" or "id_marca" contains "marca"
                        bool nameMatch = cleanSrc.Contains(cleanTargetTable) || cleanTargetTable.Contains(cleanSrc);

                        if (!nameMatch) continue;

                        // Perform a statistical value coverage check to verify confidence
                        double coverage = await CalculateCoverageAsync(conn, srcFullName, srcCol.ColumnName, targetFullName, targetCol.ColumnName, cancellationToken);
                        
                        if (coverage > 30.0) // At least 30% coverage of values to represent a valid reference
                        {
                            var evidences = new List<string>
                            {
                                $"Compatible data types: {srcCol.DataType} -> {targetCol.DataType}",
                                $"Column '{srcCol.ColumnName}' matches target table '{targetTable.TableName}' name patterns",
                                $"Value overlap coverage: {Math.Round(coverage, 2)}%"
                            };

                            var confidence = 0.5m + ((decimal)coverage / 200m); // Base 50% + up to 50% from coverage
                            if (srcColLower.Contains(cleanTargetTable)) confidence += 0.1m;
                            confidence = Math.Min(confidence, 0.95m);

                            inferred.Add(new InferredRelationship(
                                SourceTable: srcFullName,
                                SourceColumn: srcCol.ColumnName,
                                TargetTable: targetFullName,
                                TargetColumn: targetCol.ColumnName,
                                RelationshipType: "InferredRelationship",
                                Confidence: Math.Round(confidence, 2),
                                Evidences: evidences,
                                Cardinality: "many-to-one",
                                CoveragePercentage: Math.Round(coverage, 2)
                            ));
                        }
                    }
                }
            }
        }

        return inferred;
    }

    private bool AreTypesCompatible(string type1, string type2)
    {
        type1 = type1.ToLowerInvariant();
        type2 = type2.ToLowerInvariant();

        if (type1 == type2) return true;

        bool isInt1 = type1.Contains("int") || type1.Contains("serial");
        bool isInt2 = type2.Contains("int") || type2.Contains("serial");
        if (isInt1 && isInt2) return true;

        bool isChar1 = type1.Contains("char") || type1.Contains("text");
        bool isChar2 = type2.Contains("char") || type2.Contains("text");
        if (isChar1 && isChar2) return true;

        return false;
    }

    private string CleanColumnName(string name)
    {
        name = name.ToLowerInvariant();
        if (name.StartsWith("cod")) name = name.Substring(3);
        if (name.StartsWith("id_")) name = name.Substring(3);
        if (name.EndsWith("_id")) name = name.Substring(0, name.Length - 3);
        if (name.Contains("codigo")) name = name.Replace("codigo", "");
        return name.Replace("_", "").Replace("-", "");
    }

    private string CleanTableName(string name)
    {
        name = name.ToLowerInvariant();
        if (name.StartsWith("cad")) name = name.Substring(3);
        if (name.StartsWith("tb_")) name = name.Substring(3);
        if (name.EndsWith("s")) name = name.Substring(0, name.Length - 1); // remove plural
        return name.Replace("_", "").Replace("-", "");
    }

    private async Task<double> CalculateCoverageAsync(
        NpgsqlConnection conn,
        string srcTable,
        string srcCol,
        string targetTable,
        string targetCol,
        CancellationToken cancellationToken)
    {
        try
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $@"
                WITH src_vals AS (
                    SELECT DISTINCT ""{srcCol}"" AS val 
                    FROM {srcTable} 
                    WHERE ""{srcCol}"" IS NOT NULL
                ),
                matched AS (
                    SELECT COUNT(*) AS cnt 
                    FROM src_vals s
                    JOIN {targetTable} t ON s.val::text = t.""{targetCol}""::text
                ),
                total AS (
                    SELECT COUNT(*) AS cnt FROM src_vals
                )
                SELECT 
                    CASE 
                        WHEN t.cnt = 0 THEN 0.0 
                        ELSE (m.cnt::double precision / t.cnt::double precision) * 100.0 
                    END
                FROM matched m, total t;";

            var res = await cmd.ExecuteScalarAsync(cancellationToken);
            return res != null ? Convert.ToDouble(res) : 0.0;
        }
        catch
        {
            return 0.0;
        }
    }
}
