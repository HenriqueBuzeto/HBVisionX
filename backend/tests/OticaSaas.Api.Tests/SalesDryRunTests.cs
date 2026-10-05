using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Sales.Canonical;
using OticaSaas.Application.DataMigrations.Sales.Deduplication;
using OticaSaas.Application.DataMigrations.Sales.Mapping;
using OticaSaas.Application.DataMigrations.Sales.Orchestration;
using OticaSaas.Application.DataMigrations.Sales.Reconciliation;
using OticaSaas.Application.DataMigrations.Sales.Resolution;
using OticaSaas.Application.DataMigrations.Sales.Validation;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.DataMigrations.Connectors;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class SalesDryRunTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_sales_dryrun_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private string CreateLegacySalesDatabase()
    {
        var dbPath = $"legacy_sales_dryrun_{Guid.NewGuid():N}.db";
        var connStr = $"Data Source={dbPath};Pooling=False;";

        using (var conn = new SqliteConnection(connStr))
        {
            conn.Open();

            // Tables setup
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
                    );
                    CREATE TABLE venda_item (
                        id TEXT PRIMARY KEY,
                        venda_id TEXT,
                        produto_id TEXT,
                        grade_id TEXT,
                        qtd REAL,
                        preco_unitario REAL,
                        desconto REAL,
                        total REAL
                    );
                    CREATE TABLE receber (
                        id TEXT PRIMARY KEY,
                        venda_id TEXT,
                        numero_parcela INTEGER,
                        vencimento TEXT,
                        valor REAL,
                        valor_pago REAL,
                        status TEXT
                    );
                    CREATE TABLE venda_pagto (
                        id TEXT PRIMARY KEY,
                        venda_id TEXT,
                        valor REAL,
                        forma_pagto TEXT,
                        caixa_id TEXT
                    );";
                cmd.ExecuteNonQuery();
            }

            // Seed 10 scenarios
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    -- 1. Concluída à vista (ReadyForPromotion)
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total)
                    VALUES ('V1', '1001', '2026-07-21 12:00:00', 'F', 'CLI1', 'VEND1', 'FIL1', 100.0, 0.0, 0.0, 100.0);
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI1', 'V1', 'PROD1', NULL, 1, 100.0, 0.0, 100.0);
                    INSERT INTO venda_pagto (id, venda_id, valor, forma_pagto, caixa_id)
                    VALUES ('VP1', 'V1', 100.0, 'PIX', 'CX1');

                    -- 2. Entrada + parcelas (ReadyForPromotion)
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total)
                    VALUES ('V2', '1002', '2026-07-21 12:00:00', 'F', 'CLI1', 'VEND1', 'FIL1', 150.0, 0.0, 0.0, 150.0);
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI2', 'V2', 'PROD1', NULL, 1, 150.0, 0.0, 150.0);
                    INSERT INTO venda_pagto (id, venda_id, valor, forma_pagto, caixa_id)
                    VALUES ('VP2', 'V2', 50.0, 'CASH', 'CX1');
                    INSERT INTO receber (id, venda_id, numero_parcela, vencimento, valor, valor_pago, status)
                    VALUES ('R1', 'V2', 1, '2026-08-21', 100.0, 0.0, 'Pending');

                    -- 3. Parcelada (ReadyForPromotion)
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total)
                    VALUES ('V3', '1003', '2026-07-21 12:00:00', 'F', 'CLI1', 'VEND1', 'FIL1', 200.0, 0.0, 0.0, 200.0);
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI3', 'V3', 'PROD1', NULL, 1, 200.0, 0.0, 200.0);
                    INSERT INTO receber (id, venda_id, numero_parcela, vencimento, valor, valor_pago, status)
                    VALUES ('R2', 'V3', 1, '2026-08-21', 100.0, 0.0, 'Pending');
                    INSERT INTO receber (id, venda_id, numero_parcela, vencimento, valor, valor_pago, status)
                    VALUES ('R3', 'V3', 2, '2026-09-21', 100.0, 0.0, 'Pending');

                    -- 4. Consumidor anônimo (ReadyForPromotion)
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total)
                    VALUES ('V4', '1004', '2026-07-21 12:00:00', 'F', '0', 'VEND1', 'FIL1', 50.0, 0.0, 0.0, 50.0);
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI4', 'V4', 'PROD1', NULL, 1, 50.0, 0.0, 50.0);
                    INSERT INTO venda_pagto (id, venda_id, valor, forma_pagto, caixa_id)
                    VALUES ('VP3', 'V4', 50.0, 'PIX', 'CX1');

                    -- 5. Produto com variante (ReadyForPromotion)
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total)
                    VALUES ('V5', '1005', '2026-07-21 12:00:00', 'F', 'CLI1', 'VEND1', 'FIL1', 120.0, 0.0, 0.0, 120.0);
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI5', 'V5', 'PROD1', 'GR1', 1, 120.0, 0.0, 120.0);
                    INSERT INTO venda_pagto (id, venda_id, valor, forma_pagto, caixa_id)
                    VALUES ('VP4', 'V5', 120.0, 'DEBIT', 'CX1');

                    -- 6. Produto sem variante (ReadyForPromotion)
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total)
                    VALUES ('V6', '1006', '2026-07-21 12:00:00', 'F', 'CLI1', 'VEND1', 'FIL1', 80.0, 0.0, 0.0, 80.0);
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI6', 'V6', 'PROD2', NULL, 1, 80.0, 0.0, 80.0);
                    INSERT INTO venda_pagto (id, venda_id, valor, forma_pagto, caixa_id)
                    VALUES ('VP5', 'V6', 80.0, 'PIX', 'CX1');

                    -- 7. Cancelada (HistoricalOnly)
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total, cancelado_em)
                    VALUES ('V7', '1007', '2026-07-21 12:00:00', 'C', 'CLI1', 'VEND1', 'FIL1', 100.0, 0.0, 0.0, 100.0, '2026-07-21 12:30:00');
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI7', 'V7', 'PROD1', NULL, 1, 100.0, 0.0, 100.0);

                    -- 8. Cliente órfão real (Quarantined / MIG-SALE-001)
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total)
                    VALUES ('V8', '1008', '2026-07-21 12:00:00', 'F', 'INVALID_CLI', 'VEND1', 'FIL1', 100.0, 0.0, 0.0, 100.0);
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI8', 'V8', 'PROD1', NULL, 1, 100.0, 0.0, 100.0);
                    INSERT INTO venda_pagto (id, venda_id, valor, forma_pagto, caixa_id)
                    VALUES ('VP6', 'V8', 100.0, 'PIX', 'CX1');

                    -- 9. Divergência matemática (Quarantined / MIG-SALE-004)
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total)
                    VALUES ('V9', '1009', '2026-07-21 12:00:00', 'F', 'CLI1', 'VEND1', 'FIL1', 100.0, 0.0, 0.0, 95.0);
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI9', 'V9', 'PROD1', NULL, 1, 100.0, 0.0, 100.0);

                    -- 10. Divergência financeira (Quarantined / MIG-SALE-005)
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total)
                    VALUES ('V10', '1010', '2026-07-21 12:00:00', 'F', 'CLI1', 'VEND1', 'FIL1', 100.0, 0.0, 0.0, 100.0);
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI10', 'V10', 'PROD1', NULL, 1, 100.0, 0.0, 100.0);
                    INSERT INTO venda_pagto (id, venda_id, valor, forma_pagto, caixa_id)
                    VALUES ('VP7', 'V10', 80.0, 'PIX', 'CX1');
                ";
                cmd.ExecuteNonQuery();
            }
        }

        return connStr;
    }

    [Fact]
    public async Task SalesAggregateMigrationService_ExecutesDryRun_ReturnsExpectedCountsAndReproducibleHash()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var sellerUserId = Guid.NewGuid();
        var product1Id = Guid.NewGuid();
        var product2Id = Guid.NewGuid();
        var variant1Id = Guid.NewGuid();

        // 1. Set up target DbContext and seed resolved entities
        using var db = CreateContext();

        // Anonymous Customer
        var anonymousCustomerId = Guid.NewGuid();
        db.Customers.Add(new Customer
        {
            Id = anonymousCustomerId,
            TenantId = tenantId,
            Name = "Consumidor Não Identificado"
        });

        await db.SaveChangesAsync();

        // Seed MigrationImportedEntities references
        var jobGuid = Guid.NewGuid();
        db.MigrationImportedEntities.AddRange(new List<MigrationImportedEntity>
        {
            new() { TenantId = tenantId, MigrationJobId = jobGuid, SourceTableName = "cliente", SourcePrimaryKey = "ANONYMOUS_CUSTOMER", EntityType = "Customer", EntityId = anonymousCustomerId, ImportedByUserId = Guid.Empty },
            new() { TenantId = tenantId, MigrationJobId = jobGuid, SourceTableName = "cliente", SourcePrimaryKey = "CLI1", EntityType = "Customer", EntityId = Guid.NewGuid(), ImportedByUserId = Guid.Empty },
            new() { TenantId = tenantId, MigrationJobId = jobGuid, SourceTableName = "vendedor", SourcePrimaryKey = "VEND1", EntityType = "User", EntityId = sellerUserId, ImportedByUserId = Guid.Empty },
            new() { TenantId = tenantId, MigrationJobId = jobGuid, SourceTableName = "filial", SourcePrimaryKey = "FIL1", EntityType = "Branch", EntityId = branchId, ImportedByUserId = Guid.Empty },
            new() { TenantId = tenantId, MigrationJobId = jobGuid, SourceTableName = "produto", SourcePrimaryKey = "PROD1", EntityType = "Product", EntityId = product1Id, ImportedByUserId = Guid.Empty },
            new() { TenantId = tenantId, MigrationJobId = jobGuid, SourceTableName = "produto", SourcePrimaryKey = "PROD2", EntityType = "Product", EntityId = product2Id, ImportedByUserId = Guid.Empty },
            new() { TenantId = tenantId, MigrationJobId = jobGuid, SourceTableName = "produto_grade", SourcePrimaryKey = "GR1", EntityType = "ProductVariant", EntityId = variant1Id, ImportedByUserId = Guid.Empty }
        });

        await db.SaveChangesAsync();

        // 2. Set up legacy DB
        var legacyConnStr = CreateLegacySalesDatabase();

        // 3. Initialize Services
        var datasetBuilder = new SqliteSalesSourceDatasetBuilder();
        var mapper = new SalesCanonicalMapper();
        var resolver = new SalesReferenceResolver(db);
        var validator = new SalesMigrationValidator();
        var deduplication = new SalesDeduplicationService(db);
        var reconciliation = new SalesReconciliationService();
        var hasher = new SalesPromotionPlanHasher();

        var service = new SalesAggregateMigrationService(
            datasetBuilder, mapper, resolver, validator, deduplication, reconciliation, hasher
        );

        string approvedBlueprintHash = "a59698e4c134130b1f517c6135589c70f456328baa537a787c0185553dd4ec3a";

        // 4. Run Dry Run twice to verify hash determinism
        var summary1 = await service.ExecuteDryRunAsync(legacyConnStr, tenantId.ToString(), branchId.ToString(), approvedBlueprintHash, CancellationToken.None);
        var summary2 = await service.ExecuteDryRunAsync(legacyConnStr, tenantId.ToString(), branchId.ToString(), approvedBlueprintHash, CancellationToken.None);

        summary1.SalesPromotionPlanHash.Should().Be(summary2.SalesPromotionPlanHash);

        // 5. Write Markdown Report to the artifacts directory
        // 5. Write Markdown Report to a temp file
        string reportPath = Path.Combine(Path.GetTempPath(), $"dry_run_report_{Guid.NewGuid():N}.md");
        var reportContent = $@"# SALES DRY RUN REPORT

**Approved Sales Blueprint Hash:** `{approvedBlueprintHash}`
**Sales Promotion Plan Hash:** `{summary1.SalesPromotionPlanHash}`

## Execução e Totais do Dry Run
- **Total de Vendas Analisadas:** {summary1.TotalSaleAggregates}
- **ReadyForPromotion:** {summary1.ReadyForPromotion}
- **HistoricalOnly:** {summary1.HistoricalOnly}
- **Quarantined (Erros de Validação):** {summary1.Quarantined}
- **Conflict:** {summary1.Conflict}
- **ManualReview:** {summary1.ManualReview}
- **IgnoredWithJustification:** {summary1.IgnoredWithJustification}
- **TechnicalFailureCount:** {summary1.TechnicalFailureCount}

## Logs de Execução
```
{string.Join(Environment.NewLine, summary1.Logs)}
```
";
        await File.WriteAllTextAsync(reportPath, reportContent);
        Console.WriteLine(reportContent); // output for xunit

        // 6. Assert counts
        summary1.ReadyForPromotion.Should().Be(6, $"Details: Total={summary1.TotalSaleAggregates}, Ready={summary1.ReadyForPromotion}, Quarantine={summary1.Quarantined}, Technical={summary1.TechnicalFailureCount}, Conflict={summary1.Conflict}, ManualReview={summary1.ManualReview}, Ignored={summary1.IgnoredWithJustification}, Hist={summary1.HistoricalOnly}. Logs: " + string.Join(" | ", summary1.Logs));
        summary1.TotalSaleAggregates.Should().Be(10);
        summary1.HistoricalOnly.Should().Be(1); // V7 (Cancelled)
        summary1.Quarantined.Should().Be(3); // V8 (Client), V9 (Math), V10 (Finance)
        summary1.TechnicalFailureCount.Should().Be(0);

        // Clean up legacy database file
        try
        {
            var dbFile = legacyConnStr.Split(';').First().Split('=').Last();
            if (File.Exists(dbFile))
            {
                File.Delete(dbFile);
            }
        }
        catch { }
    }
}
