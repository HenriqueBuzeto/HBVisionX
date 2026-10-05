using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Product.Canonical;
using OticaSaas.Application.DataMigrations.Product.Deduplication;
using OticaSaas.Application.DataMigrations.Product.Mapping;
using OticaSaas.Application.DataMigrations.Product.Resolution;
using OticaSaas.Application.DataMigrations.Product.Validation;
using OticaSaas.Application.DataMigrations.Product.Promotion;
using OticaSaas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OticaSaas.Application.DataMigrations.Product.Orchestration;

public sealed class ProductAggregateMigrationService : IProductAggregateMigrationService
{
    private readonly IProductSourceDatasetBuilder _datasetBuilder;
    private readonly IProductCanonicalMapper _canonicalMapper;
    private readonly IProductReferenceResolver _referenceResolver;
    private readonly IProductMigrationValidator _migrationValidator;
    private readonly IProductDeduplicationService _deduplicationService;
    private readonly IProductReconciliationService _reconciliationService;
    private readonly IProductPromotionService _promotionService;
    private readonly AppDbContext _dbContext;

    public ProductAggregateMigrationService(
        IProductSourceDatasetBuilder datasetBuilder,
        IProductCanonicalMapper canonicalMapper,
        IProductReferenceResolver referenceResolver,
        IProductMigrationValidator migrationValidator,
        IProductDeduplicationService deduplicationService,
        IProductReconciliationService reconciliationService,
        IProductPromotionService promotionService,
        AppDbContext dbContext)
    {
        _datasetBuilder = datasetBuilder;
        _canonicalMapper = canonicalMapper;
        _referenceResolver = referenceResolver;
        _migrationValidator = migrationValidator;
        _deduplicationService = deduplicationService;
        _reconciliationService = reconciliationService;
        _promotionService = promotionService;
        _dbContext = dbContext;
    }

    public async Task<ProductDryRunReport> ExecuteDryRunAsync(
        Guid migrationJobId,
        string connectionString,
        int? limit,
        CancellationToken cancellationToken)
    {
        int totalRead = 0;
        int valid = 0;
        int invalid = 0;
        int duplicate = 0;
        int quarantine = 0;

        try
        {
            // 1. Build Legacy Dataset
            var rawDataset = await _datasetBuilder.BuildSourceDatasetAsync(connectionString, limit, cancellationToken);
            totalRead = rawDataset.Count;

            foreach (var row in rawDataset)
            {
                // 2. Map to Canonical Aggregate
                var aggregate = await _canonicalMapper.MapToAggregateAsync(row, cancellationToken);

                // 3. Validate
                var validationResult = await _migrationValidator.ValidateAggregateAsync(aggregate, cancellationToken);
                if (!validationResult.IsValid)
                {
                    invalid++;
                    quarantine++;
                    continue;
                }

                // 4. Deduplicate
                var dedupResult = await _deduplicationService.DeduplicateAsync(Guid.Empty, aggregate.Product, cancellationToken);
                if (dedupResult.Action == "Update" || dedupResult.Action == "Skip")
                {
                    duplicate++;
                }
                else if (dedupResult.Action == "ManualReview")
                {
                    invalid++;
                }
                else
                {
                    valid++;
                }
            }

            return new ProductDryRunReport(
                TotalRead: totalRead,
                Valid: valid,
                Invalid: invalid,
                Duplicate: duplicate,
                Quarantine: quarantine,
                FirstErrorMessage: null,
                FirstErrorStack: null
            );
        }
        catch (Exception ex)
        {
            return new ProductDryRunReport(
                TotalRead: totalRead,
                Valid: 0,
                Invalid: 0,
                Duplicate: 0,
                Quarantine: 0,
                FirstErrorMessage: ex.Message,
                FirstErrorStack: ex.StackTrace
            );
        }
    }

    public async Task<ProductImportResult> ExecuteImportAsync(
        Guid migrationJobId,
        string connectionString,
        bool replaceExisting,
        int? limit,
        CancellationToken cancellationToken)
    {
        // Get target tenant/branch IDs from active Job in db
        var job = await _dbContext.MigrationJobs.FindAsync(new object[] { migrationJobId }, cancellationToken);
        if (job == null)
        {
            return new ProductImportResult(false, 0, "Migration job not found.");
        }

        var rawDataset = await _datasetBuilder.BuildSourceDatasetAsync(connectionString, limit, cancellationToken);
        int importedCount = 0;

        foreach (var row in rawDataset)
        {
            var aggregate = await _canonicalMapper.MapToAggregateAsync(row, cancellationToken);

            // Validation
            var validationResult = await _migrationValidator.ValidateAggregateAsync(aggregate, cancellationToken);
            if (!validationResult.IsValid)
            {
                continue; // Skip quarantined or invalid products like PRD-999
            }

            var isRelational = _dbContext.Database.IsRelational();
            using var transaction = isRelational ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;
            try
            {
                var dedupResult = await _deduplicationService.DeduplicateAsync(job.TargetTenantId, aggregate.Product, cancellationToken);
                if (dedupResult.Action == "Skip" || (dedupResult.Action == "Update" && !replaceExisting))
                {
                    if (transaction != null) await transaction.RollbackAsync(cancellationToken);
                    continue;
                }

                var resolvedRefs = await _referenceResolver.ResolveReferencesAsync(job.TargetTenantId, aggregate.Product, cancellationToken);

                var promoResult = await _promotionService.PromoteProductAsync(
                    job.TargetTenantId,
                    job.TargetBranchId,
                    migrationJobId,
                    aggregate,
                    resolvedRefs,
                    replaceExisting,
                    cancellationToken
                );

                if (promoResult.Success)
                {
                    importedCount++;
                    await _dbContext.SaveChangesAsync(cancellationToken);
                    if (transaction != null) await transaction.CommitAsync(cancellationToken);
                }
                else
                {
                    if (transaction != null) await transaction.RollbackAsync(cancellationToken);
                }
            }
            catch
            {
                if (transaction != null) await transaction.RollbackAsync(cancellationToken);
                throw; // propagate to technical failure if DB fails
            }
        }

        return new ProductImportResult(
            Success: true,
            ImportedCount: importedCount,
            Message: $"Importação concluída. {importedCount} agregados promovidos."
        );
    }

    public static string GeneratePlanHash(string blueprintHash)
    {
        var planData = new Dictionary<string, object>
        {
            { "blueprintHash", blueprintHash },
            { "schemaVersion", "1.0.0" },
            { "targetTables", new[] { "products", "product_barcodes", "product_brands", "product_categories", "stock_balances", "stock_movements" } },
            { "temporalCutoff", "2026-07-31T23:59:59Z" },
            { "cutoffTimezone", "America/Sao_Paulo" },
            { "atomicLevel", "Aggregate" },
            { "deduplicationScoping", "Tenant" },
            { "skuFallbackStrategy", "MIG-Prefix" }
        };

        var options = new JsonSerializerOptions { WriteIndented = false };
        string canonicalJson = JsonSerializer.Serialize(planData, options);

        using var sha = SHA256.Create();
        byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(canonicalJson));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
