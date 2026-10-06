using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using OticaSaas.Application.DataMigrations.Sales.Blueprint;
using OticaSaas.Application.DataMigrations.Sales.Discovery;
using OticaSaas.Infrastructure.DataMigrations.Connectors;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class SalesDiscoveryTests
{
    private string CreateTestLegacySalesDatabase()
    {
        var dbPath = $"test_legacy_sales_{Guid.NewGuid():N}.db";
        var connStr = $"Data Source={dbPath};Pooling=False;";

        using (var conn = new SqliteConnection(connStr))
        {
            conn.Open();

            // Create venda (Sale Header)
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    CREATE TABLE venda (
                        id TEXT PRIMARY KEY,
                        numero TEXT,
                        data TEXT,
                        status TEXT,
                        cliente_id TEXT,
                        vendedor_id TEXT,
                        filial_id TEXT,
                        subtotal REAL,
                        desconto REAL,
                        acrescimo REAL,
                        total REAL,
                        cancelado_em TEXT,
                        caixa_id TEXT
                    );";
                cmd.ExecuteNonQuery();
            }

            // Create venda_item (Sale Items)
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    CREATE TABLE venda_item (
                        id TEXT PRIMARY KEY,
                        venda_id TEXT,
                        produto_id TEXT,
                        grade_id TEXT,
                        qtd REAL,
                        preco_unitario REAL,
                        desconto REAL,
                        total REAL
                    );";
                cmd.ExecuteNonQuery();
            }

            // Create receber (Receivables)
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    CREATE TABLE receber (
                        id TEXT PRIMARY KEY,
                        venda_id TEXT,
                        numero_parcela INTEGER,
                        vencimento TEXT,
                        valor REAL,
                        valor_pago REAL,
                        status TEXT
                    );";
                cmd.ExecuteNonQuery();
            }

            // Create venda_pagto (Payments)
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    CREATE TABLE venda_pagto (
                        id TEXT PRIMARY KEY,
                        venda_id TEXT,
                        valor REAL,
                        forma_pagto TEXT,
                        caixa_id TEXT
                    );";
                cmd.ExecuteNonQuery();
            }

            // Insert sample data
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total)
                    VALUES ('V1', '1001', '2026-07-21 12:00:00', 'Completed', 'C1', 'S1', 'B1', 150.0, 10.0, 0.0, 140.0);";
                cmd.ExecuteNonQuery();
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI1', 'V1', 'P1', 'G1', 1.0, 150.0, 10.0, 140.0);";
                cmd.ExecuteNonQuery();
            }
        }

        return connStr;
    }

    [Fact]
    public void SalesDomainGraphFilter_FiltersSalesTablesCorrectly()
    {
        var filter = new SalesDomainGraphFilter();
        var allTables = new List<string>
        {
            "venda",
            "venda_item",
            "cliente",
            "grupo",
            "tab_produtos_audit",
            "receber",
            "comissao",
            "outra_tabela"
        };

        var filtered = filter.FilterSalesTables(allTables);

        filtered.Should().Contain("venda");
        filtered.Should().Contain("venda_item");
        filtered.Should().Contain("receber");
        filtered.Should().Contain("comissao");
        filtered.Should().NotContain("outra_tabela");
    }

    [Fact]
    public async Task SalesBlueprintBuilder_GeneratesReproducibleHash_AndWritesBlueprintReport()
    {
        var connStr = CreateTestLegacySalesDatabase();

        var connector = new SqliteSourceConnector();
        var filter = new SalesDomainGraphFilter();
        var analyzer = new SalesRelationshipAnalyzer();
        var builder = new SalesBlueprintBuilder(connector, filter, analyzer);

        // Run execution 1
        var result1 = await builder.BuildBlueprintAsync(connStr, CancellationToken.None);

        // Run execution 2
        var result2 = await builder.BuildBlueprintAsync(connStr, CancellationToken.None);

        // Verify reproducible hash
        result1.ApprovedSalesBlueprintHash.Should().Be(result2.ApprovedSalesBlueprintHash);

        // Verify blueprint report generation and write to isolated temporary test path
        result1.BlueprintMarkdownReport.Should().NotBeNullOrWhiteSpace();
        string tempDir = Path.Combine(Path.GetTempPath(), "otica_test_artifacts_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        string reportPath = Path.Combine(tempDir, "SALES_MIGRATION_BLUEPRINT.md");

        try
        {
            await File.WriteAllTextAsync(reportPath, result1.BlueprintMarkdownReport);
            File.Exists(reportPath).Should().BeTrue();
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, recursive: true); } catch { }
            }
        }

        // Cleanup test DB file
        try
        {
            var dbFile = connStr.Split(';').First().Split('=').Last();
            if (System.IO.File.Exists(dbFile))
            {
                System.IO.File.Delete(dbFile);
            }
        }
        catch { }
    }
}
