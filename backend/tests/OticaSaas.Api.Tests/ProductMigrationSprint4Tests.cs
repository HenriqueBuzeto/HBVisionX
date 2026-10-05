using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Product.Canonical;
using OticaSaas.Application.DataMigrations.Product.Deduplication;
using OticaSaas.Application.DataMigrations.Product.Hash;
using OticaSaas.Application.DataMigrations.Product.Mapping;
using OticaSaas.Application.DataMigrations.Product.Orchestration;
using OticaSaas.Application.DataMigrations.Product.Promotion;
using OticaSaas.Application.DataMigrations.Product.Resolution;
using OticaSaas.Application.DataMigrations.Product.Validation;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class ProductMigrationSprint4Tests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_product_migration_tests_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    private string CreateTestSqliteDatabase()
    {
        var dbPath = $"test_legacy_products_{Guid.NewGuid():N}.db";
        var connStr = $"Data Source={dbPath};Pooling=False;";

        using (var conn = new SqliteConnection(connStr))
        {
            conn.Open();

            // Create tab_produtos_audit
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    CREATE TABLE tab_produtos_audit (
                        codigo TEXT PRIMARY KEY,
                        descricao TEXT,
                        referencia1 TEXT,
                        codigo_barras TEXT,
                        valor_venda REAL,
                        valor_compra REAL,
                        genero TEXT,
                        receita TEXT,
                        modelo TEXT,
                        calibre TEXT,
                        cor TEXT,
                        data_audit TEXT,
                        acao_audit TEXT
                    );";
                cmd.ExecuteNonQuery();
            }

            // Create produto_grade
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    CREATE TABLE produto_grade (
                        codigo TEXT PRIMARY KEY,
                        codigo_produto TEXT,
                        sku TEXT,
                        codigo_barras TEXT,
                        codigo_cor TEXT,
                        codigo_tamanho TEXT,
                        estoque REAL
                    );";
                cmd.ExecuteNonQuery();
            }

            // Create produto_lote
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    CREATE TABLE produto_lote (
                        pk TEXT PRIMARY KEY,
                        codigo_produto TEXT,
                        lote TEXT,
                        qtd REAL
                    );";
                cmd.ExecuteNonQuery();
            }

            // Create produtos_estoque
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    CREATE TABLE produtos_estoque (
                        lancamento TEXT PRIMARY KEY,
                        codigo_produto TEXT,
                        qtd_antiga REAL,
                        qtd_nova REAL,
                        data TEXT,
                        motivo TEXT
                    );";
                cmd.ExecuteNonQuery();
            }

            // Insert 9 Valid products
            for (int i = 1; i <= 9; i++)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    INSERT INTO tab_produtos_audit (codigo, descricao, referencia1, codigo_barras, valor_venda, valor_compra, acao_audit, data_audit)
                    VALUES ($code, $desc, $sku, $ean, 100.0, 50.0, 'I', '2026-07-21 10:00:00');";
                cmd.Parameters.AddWithValue("code", $"PRD-{i}");
                cmd.Parameters.AddWithValue("desc", $"Produto Legado {i}");
                cmd.Parameters.AddWithValue("sku", $"SKU-{i}");
                cmd.Parameters.AddWithValue("ean", $"78900000000{i:D2}");
                cmd.ExecuteNonQuery();
            }

            // Insert 1 Invalid/Quarantined product (PRD-999 with negative price)
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    INSERT INTO tab_produtos_audit (codigo, descricao, referencia1, codigo_barras, valor_venda, valor_compra, acao_audit, data_audit)
                    VALUES ('PRD-999', 'Produto Quarentenado', 'SKU-999', '789000000099', -25.0, 10.0, 'I', '2026-07-21 10:00:00');";
                cmd.ExecuteNonQuery();
            }
        }

        return connStr;
    }

    [Fact]
    public async Task PhysicalPromotion_ExecutesSuccessfullyFor9EligibleAggregates_AndKeeps1Quarantined()
    {
        var connStr = CreateTestSqliteDatabase();
        using var db = CreateContext();

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        // Register job
        var job = new MigrationJob
        {
            Id = jobId,
            TenantId = tenantId,
            TargetTenantId = tenantId,
            
            CreatedByUserId = Guid.NewGuid(),
            Status = MigrationJobState.Draft.ToString().ToString().ToString(),
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.MigrationJobs.Add(job);
        await db.SaveChangesAsync();

        // Setup services
        var datasetBuilder = new ProductSourceDatasetBuilder();
        var canonicalMapper = new ProductCanonicalMapper();
        var referenceResolver = new ProductReferenceResolver(db);
        var migrationValidator = new ProductMigrationValidator();
        var deduplicationService = new ProductDeduplicationService(db);
        var reconciliationService = new ProductReconciliationService(db);
        var hashCalculator = new ProductBusinessHashCalculator();
        var promotionService = new ProductPromotionService(db, hashCalculator);

        var orchestrator = new ProductAggregateMigrationService(
            datasetBuilder,
            canonicalMapper,
            referenceResolver,
            migrationValidator,
            deduplicationService,
            reconciliationService,
            promotionService,
            db
        );

        // Run physical promotion
        var result = await orchestrator.ExecuteImportAsync(jobId, connStr, false, null, CancellationToken.None);

        result.Success.Should().BeTrue();
        result.ImportedCount.Should().Be(9);

        // Verify Products promoted in target operational table
        var promotedProducts = await db.Products.Where(p => p.TenantId == tenantId).ToListAsync();
        promotedProducts.Count.Should().Be(9);

        // Verify quarantined PRD-999 is NOT in the destination Products table
        var quarantinedProduct = promotedProducts.FirstOrDefault(p => p.Sku == "SKU-999");
        quarantinedProduct.Should().BeNull();

        // Verify Idempotency Gate (run again and check for 0 new inserts)
        var retryResult = await orchestrator.ExecuteImportAsync(jobId, connStr, false, null, CancellationToken.None);
        retryResult.Success.Should().BeTrue();
        
        var promotedProductsAfterRetry = await db.Products.Where(p => p.TenantId == tenantId).ToListAsync();
        promotedProductsAfterRetry.Count.Should().Be(9); // Should remain 9, no duplicates!

        // test rollback service
        var rollbackService = new ProductRollbackService(db, hashCalculator);
        
        // Simular alteração manual para forçar RollbackConflict em um produto (modificando campo de negócio que afeta o hash)
        var modifiedProduct = promotedProducts.First();
        modifiedProduct.Name = "Modificado Manualmente";
        await db.SaveChangesAsync();

        var rollbackResult = await rollbackService.ExecuteRollbackAsync(tenantId, jobId, CancellationToken.None);
        rollbackResult.Success.Should().BeTrue(because: rollbackResult.Message);
        rollbackResult.CleanedCount.Should().Be(8); // 8 reverted, 1 kept due to conflict

        var remainingProducts = await db.Products.Where(p => p.TenantId == tenantId).ToListAsync();
        remainingProducts.Count.Should().Be(1); // Only the modified product remains
        remainingProducts.First().Name.Should().Be("Modificado Manualmente");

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



