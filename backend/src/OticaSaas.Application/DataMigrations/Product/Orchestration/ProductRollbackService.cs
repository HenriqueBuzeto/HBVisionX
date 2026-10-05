using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Product.Hash;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Product.Orchestration;

public sealed class ProductRollbackService : IProductRollbackService
{
    private readonly AppDbContext _dbContext;
    private readonly IProductBusinessHashCalculator _hashCalculator;

    public ProductRollbackService(
        AppDbContext dbContext,
        IProductBusinessHashCalculator hashCalculator)
    {
        _dbContext = dbContext;
        _hashCalculator = hashCalculator;
    }

    public async Task<ProductRollbackResult> ExecuteRollbackAsync(
        Guid tenantId,
        Guid migrationJobId,
        CancellationToken cancellationToken)
    {
        var isRelational = _dbContext.Database.IsRelational();
        using var transaction = isRelational ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            // 1. Get all imported entity links for this job
            var importedLinks = await _dbContext.MigrationImportedEntities
                .Where(e => e.TenantId == tenantId && e.MigrationJobId == migrationJobId)
                .ToListAsync(cancellationToken);

            int cleanedCount = 0;
            int conflictCount = 0;

            // Delete products and barcodes next (Checking for RollbackConflict via Business Hash)
            var productLinks = importedLinks.Where(l => l.TargetTableName == "products").ToList();
            foreach (var link in productLinks)
            {
                if (Guid.TryParse(link.TargetRecordId, out var productId))
                {
                    var product = await _dbContext.Products.FindAsync(new object[] { productId }, cancellationToken);
                    if (product != null)
                    {
                        // Get imported hash from EntityType ("ProductBusinessHash:v1:hash")
                        string? importedHash = null;
                        if (!string.IsNullOrWhiteSpace(link.EntityType) && link.EntityType.StartsWith("ProductBusinessHash:v1:"))
                        {
                            importedHash = link.EntityType.Replace("ProductBusinessHash:v1:", "");
                        }

                        // Load variants from db to calculate CurrentHash
                        var dbVariants = await _dbContext.ProductVariants
                            .Where(v => v.ProductId == productId)
                            .ToListAsync(cancellationToken);

                        // Find corresponding variant source keys from imported links of variants
                        var variantLinks = importedLinks
                            .Where(l => l.TargetTableName == "product_variants")
                            .ToList();

                        var variantsSnapshot = dbVariants.Select(v => {
                            var vLink = variantLinks.FirstOrDefault(vl => vl.TargetRecordId == v.Id.ToString());
                            return new VariantBusinessHashSnapshot(
                                SourceIdentity: vLink?.SourcePrimaryKey ?? v.Id.ToString(),
                                Sku: v.Sku,
                                Ean: v.Ean,
                                Color: v.Color,
                                Size: v.Size,
                                Attributes: v.Attributes,
                                IsActive: v.IsActive
                            );
                        }).ToList();

                        var currentSnapshot = new ProductBusinessHashSnapshot(
                            Version: 1,
                            Name: product.Name,
                            Sku: product.Sku,
                            Description: product.Description,
                            Price: product.Price,
                            Cost: product.Cost,
                            BrandId: product.BrandId?.ToString(),
                            CategoryId: product.CategoryId?.ToString(),
                            CollectionId: product.CollectionId?.ToString(),
                            ProductType: product.ProductType,
                            StockControl: product.StockControl,
                            IsActive: product.Status == "active",
                            Attributes: product.Attributes,
                            Variants: variantsSnapshot
                        );

                        string currentHash = _hashCalculator.Calculate(currentSnapshot);

                        // Compare hashes to detect conflict
                        if (importedHash != null && currentHash != importedHash)
                        {
                            conflictCount++;
                            continue; // RollbackConflict detected! Skip rollback for this aggregate
                        }

                        // Remove associated barcodes
                        var barcodes = await _dbContext.ProductBarcodes
                            .Where(b => b.ProductId == productId)
                            .ToListAsync(cancellationToken);
                        _dbContext.ProductBarcodes.RemoveRange(barcodes);

                        // Remove associated stock balances
                        var balances = await _dbContext.StockBalances
                            .Where(sb => sb.ProductId == productId)
                            .ToListAsync(cancellationToken);
                        _dbContext.StockBalances.RemoveRange(balances);

                        // Remove associated variants
                        _dbContext.ProductVariants.RemoveRange(dbVariants);

                        _dbContext.Products.Remove(product);
                        cleanedCount++;
                    }
                }
            }

            // Delete brands if not used by any other product
            var brandLinks = importedLinks.Where(l => l.TargetTableName == "product_brands").ToList();
            foreach (var link in brandLinks)
            {
                if (Guid.TryParse(link.TargetRecordId, out var brandId))
                {
                    bool isUsed = await _dbContext.Products.AnyAsync(p => p.BrandId == brandId, cancellationToken);
                    if (!isUsed)
                    {
                        var brand = await _dbContext.ProductBrands.FindAsync(new object[] { brandId }, cancellationToken);
                        if (brand != null)
                        {
                            _dbContext.ProductBrands.Remove(brand);
                        }
                    }
                }
            }

            // Delete categories if not used by any other product
            var categoryLinks = importedLinks.Where(l => l.TargetTableName == "product_categories").ToList();
            foreach (var link in categoryLinks)
            {
                if (Guid.TryParse(link.TargetRecordId, out var categoryId))
                {
                    bool isUsed = await _dbContext.Products.AnyAsync(p => p.CategoryId == categoryId, cancellationToken);
                    if (!isUsed)
                    {
                        var category = await _dbContext.ProductCategories.FindAsync(new object[] { categoryId }, cancellationToken);
                        if (category != null)
                        {
                            _dbContext.ProductCategories.Remove(category);
                        }
                    }
                }
            }

            // Remove imported entity links only for those successfully rolled back
            var linksToRemove = importedLinks.Where(l => 
                !productLinks.Any(pl => pl.TargetRecordId == l.TargetRecordId && l.TargetTableName == "products") ||
                _dbContext.Products.Local.All(p => p.Id.ToString() != l.TargetRecordId)
            ).ToList();
            
            _dbContext.MigrationImportedEntities.RemoveRange(linksToRemove);

            await _dbContext.SaveChangesAsync(cancellationToken);
            if (transaction != null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            string message = $"Rollback executado. Removidos {cleanedCount} produtos.";
            if (conflictCount > 0)
            {
                message += $" {conflictCount} conflitos de rollback ignorados.";
            }

            return new ProductRollbackResult(
                Success: true,
                CleanedCount: cleanedCount,
                Message: message
            );
        }
        catch (Exception ex)
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            return new ProductRollbackResult(
                Success: false,
                CleanedCount: 0,
                Message: $"Falha ao executar rollback: {ex.Message}"
            );
        }
    }
}
