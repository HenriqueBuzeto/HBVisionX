using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace OticaSaas.Application.DataMigrations.Product.Mapping;

public sealed class SqliteProductSourceDatasetBuilder : IProductSourceDatasetBuilder
{
    public async Task<List<RawProductDatasetRow>> BuildSourceDatasetAsync(
        string connectionString,
        int? limit,
        CancellationToken cancellationToken)
    {
        var rows = new List<RawProductDatasetRow>();

        using var conn = new SqliteConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        // 1. Reconstruct master products from tab_produtos_audit by grouping by codigo and taking the latest version
        var auditRows = new List<Dictionary<string, object?>>();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT * FROM tab_produtos_audit ORDER BY codigo, data_audit DESC;";
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var rowDict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    rowDict[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                }
                auditRows.Add(rowDict);
            }
        }

        // Group by codigo and take the latest row where acao_audit is not 'D' (delete)
        var groupedProducts = auditRows
            .Where(r => r.TryGetValue("codigo", out var codVal) && codVal != null)
            .GroupBy(r => r["codigo"]!.ToString()!)
            .Select(g => g.First()) // First is latest due to ORDER BY data_audit DESC
            .Where(r => !r.TryGetValue("acao_audit", out var acao) || acao?.ToString()?.ToUpperInvariant() != "D")
            .ToList();

        if (limit.HasValue)
        {
            groupedProducts = groupedProducts.Take(limit.Value).ToList();
        }

        // 2. Query variants, lots and movements for each product
        foreach (var p in groupedProducts)
        {
            var code = p["codigo"]!.ToString()!;
            var variants = new List<Dictionary<string, object?>>();
            var lots = new List<Dictionary<string, object?>>();
            var movements = new List<Dictionary<string, object?>>();

            // Query variants from produto_grade
            using (var cmdGrade = conn.CreateCommand())
            {
                cmdGrade.CommandText = "SELECT * FROM produto_grade WHERE CAST(codigo_produto AS TEXT) = @code;";
                cmdGrade.Parameters.AddWithValue("code", code);

                using var gradeReader = await cmdGrade.ExecuteReaderAsync(cancellationToken);
                while (await gradeReader.ReadAsync(cancellationToken))
                {
                    var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < gradeReader.FieldCount; i++)
                    {
                        dict[gradeReader.GetName(i)] = gradeReader.IsDBNull(i) ? null : gradeReader.GetValue(i);
                    }
                    variants.Add(dict);
                }
            }

            // Query lots from produto_lote
            using (var cmdLote = conn.CreateCommand())
            {
                cmdLote.CommandText = "SELECT * FROM produto_lote WHERE CAST(codigo_produto AS TEXT) = @code;";
                cmdLote.Parameters.AddWithValue("code", code);

                using var loteReader = await cmdLote.ExecuteReaderAsync(cancellationToken);
                while (await loteReader.ReadAsync(cancellationToken))
                {
                    var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < loteReader.FieldCount; i++)
                    {
                        dict[loteReader.GetName(i)] = loteReader.IsDBNull(i) ? null : loteReader.GetValue(i);
                    }
                    lots.Add(dict);
                }
            }

            // Query movements from produtos_estoque
            using (var cmdMov = conn.CreateCommand())
            {
                cmdMov.CommandText = "SELECT * FROM produtos_estoque WHERE CAST(codigo_produto AS TEXT) = @code;";
                cmdMov.Parameters.AddWithValue("code", code);

                using var movReader = await cmdMov.ExecuteReaderAsync(cancellationToken);
                while (await movReader.ReadAsync(cancellationToken))
                {
                    var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < movReader.FieldCount; i++)
                    {
                        dict[movReader.GetName(i)] = movReader.IsDBNull(i) ? null : movReader.GetValue(i);
                    }
                    movements.Add(dict);
                }
            }

            rows.Add(new RawProductDatasetRow(
                ProductPrimaryKey: code,
                RawFields: p,
                RawVariants: variants,
                RawLots: lots,
                RawStockMovements: movements
            ));
        }

        return rows;
    }
}
