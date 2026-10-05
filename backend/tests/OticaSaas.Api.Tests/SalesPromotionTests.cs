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
using OticaSaas.Application.DataMigrations.Sales.Hash;
using OticaSaas.Application.DataMigrations.Sales.Mapping;
using OticaSaas.Application.DataMigrations.Sales.Orchestration;
using OticaSaas.Application.DataMigrations.Sales.Promotion;
using OticaSaas.Application.DataMigrations.Sales.Reconciliation;
using OticaSaas.Application.DataMigrations.Sales.Resolution;
using OticaSaas.Application.DataMigrations.Sales.Validation;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class SalesPromotionTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_sales_promotion_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private string CreateLegacySalesDatabase()
    {
        var dbPath = $"legacy_sales_promotion_{Guid.NewGuid():N}.db";
        var connStr = $"Data Source={dbPath};Pooling=False;";

        using (var conn = new SqliteConnection(connStr))
        {
            conn.Open();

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

                    -- 8. Cliente órfão real (Quarantined)
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total)
                    VALUES ('V8', '1008', '2026-07-21 12:00:00', 'F', 'INVALID_CLI', 'VEND1', 'FIL1', 100.0, 0.0, 0.0, 100.0);
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI8', 'V8', 'PROD1', NULL, 1, 100.0, 0.0, 100.0);

                    -- 9. Divergência matemática (Quarantined)
                    INSERT INTO venda (id, numero, data, status, cliente_id, vendedor_id, filial_id, subtotal, desconto, acrescimo, total)
                    VALUES ('V9', '1009', '2026-07-21 12:00:00', 'F', 'CLI1', 'VEND1', 'FIL1', 100.0, 0.0, 0.0, 95.0);
                    INSERT INTO venda_item (id, venda_id, produto_id, grade_id, qtd, preco_unitario, desconto, total)
                    VALUES ('VI9', 'V9', 'PROD1', NULL, 1, 100.0, 0.0, 100.0);

                    -- 10. Divergência financeira (Quarantined)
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
    public async Task PhysicalPromotion_ExecutesAndHandlesIdempotencyAndRollbackCleanly()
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

        // Products
        db.Products.Add(new Product
        {
            Id = product1Id,
            TenantId = tenantId,
            Name = "Produto 1"
        });

        db.Products.Add(new Product
        {
            Id = product2Id,
            TenantId = tenantId,
            Name = "Produto 2"
        });

        // Product Variant
        db.Set<ProductVariant>().Add(new ProductVariant
        {
            Id = variant1Id,
            TenantId = tenantId,
            ProductId = product1Id,
            Sku = "SKU-GR1",
            IsActive = true
        });

        await db.SaveChangesAsync();

        // Seed mappings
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
        var replacementPolicy = new SalesReplacementPolicy(db);
        var hashCalculator = new SalesBusinessHashCalculator();
        var promotionService = new SalesPromotionService(db, replacementPolicy, hashCalculator, resolver);
        var rollbackService = new SalesRollbackService(db);

        var orchestrator = new SalesAggregateMigrationService(
            datasetBuilder, mapper, resolver, validator, deduplication, reconciliation, hasher
        );

        string approvedBlueprintHash = "a59698e4c134130b1f517c6135589c70f456328baa537a787c0185553dd4ec3a";

        // 4. Run Dry Run
        var dryRun = await orchestrator.ExecuteDryRunAsync(legacyConnStr, tenantId.ToString(), branchId.ToString(), approvedBlueprintHash, CancellationToken.None);

        // Verify Dry Run classification
        dryRun.ReadyForPromotion.Should().Be(6);
        dryRun.HistoricalOnly.Should().Be(1);
        dryRun.Quarantined.Should().Be(3);

        // Get the eligible aggregates for promotion (V1 to V7)
        var promotedAggregates = dryRun.Logs
            .Where(l => l.Contains("Validação Categoria: ReadyForPromotion") || l.Contains("Validação Categoria: HistoricalOnly"))
            .ToList();

        // Run mapping and promotion of the 7 eligible aggregates
        var datasets = await datasetBuilder.BuildDatasetAsync(legacyConnStr, CancellationToken.None);
        var canonicals = datasets.Select(d => mapper.MapToCanonical(d, tenantId.ToString(), branchId.ToString())).ToList();
        var eligible = canonicals.Where(c => c.Sale.SourcePrimaryKey != "V8" && c.Sale.SourcePrimaryKey != "V9" && c.Sale.SourcePrimaryKey != "V10").ToList();

        // 5. Physical Promotion
        var promoStats = await promotionService.PromoteSalesAsync(
            eligible, tenantId.ToString(), branchId.ToString(), jobGuid, Guid.Empty, approvedBlueprintHash, dryRun.SalesPromotionPlanHash, CancellationToken.None
        );

        await File.WriteAllLinesAsync(@"C:\Users\HB Studio Dev\.gemini\antigravity-ide\brain\c7405174-b333-48ce-882d-832906fcdf2d\promotion_debug.log", promoStats.Logs);

        promoStats.Inserted.Should().Be(7);
        promoStats.Failed.Should().Be(0);

        // Assert database records in target context
        db.Sales.IgnoreQueryFilters().Count(s => s.TenantId == tenantId).Should().Be(7);
        db.SaleItems.IgnoreQueryFilters().Count(si => si.TenantId == tenantId).Should().Be(7);
        db.SalePayments.IgnoreQueryFilters().Count(sp => sp.TenantId == tenantId).Should().Be(5);
        db.FinancialReceivables.IgnoreQueryFilters().Count(fr => fr.TenantId == tenantId).Should().Be(3);

        // Stock authority is LegacyKardex, so stock movements count should be 0
        db.StockMovements.IgnoreQueryFilters().Count(sm => sm.TenantId == tenantId).Should().Be(0);

        // 6. Idempotency Retry
        var retryStats = await promotionService.PromoteSalesAsync(
            eligible, tenantId.ToString(), branchId.ToString(), jobGuid, Guid.Empty, approvedBlueprintHash, dryRun.SalesPromotionPlanHash, CancellationToken.None
        );

        retryStats.Skipped.Should().Be(7);
        retryStats.Inserted.Should().Be(0);

        // 7. Rollback Conflict verification
        // Manually simulate financial activity on V2 (has receivable R1)
        var rec1 = await db.FinancialReceivables.IgnoreQueryFilters().FirstAsync(r => r.TenantId == tenantId && r.Amount == 100.0m);
        rec1.PaidAmount = 50.0m; // Partial payment
        await db.SaveChangesAsync();

        var rollbackConflictResult = await rollbackService.RollbackSalesJobAsync(jobGuid, tenantId.ToString(), CancellationToken.None);
        rollbackConflictResult.ConflictCount.Should().BeGreaterThanOrEqualTo(1);
        rollbackConflictResult.RevertedCount.Should().BeGreaterThanOrEqualTo(5);

        // Cleanup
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
