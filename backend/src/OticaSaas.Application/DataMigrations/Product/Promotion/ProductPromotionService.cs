using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Product.Canonical;
using OticaSaas.Application.DataMigrations.Product.Hash;
using OticaSaas.Application.DataMigrations.Product.Resolution;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Product.Promotion;

public sealed class ProductPromotionService : IProductPromotionService
{
    private readonly AppDbContext _dbContext;
    private readonly IProductBusinessHashCalculator _hashCalculator;

    public ProductPromotionService(
        AppDbContext dbContext,
        IProductBusinessHashCalculator hashCalculator)
    {
        _dbContext = dbContext;
        _hashCalculator = hashCalculator;
    }

    public async Task<PromotionResult> PromoteProductAsync(
        Guid tenantId,
        Guid targetBranchId,
        Guid migrationJobId,
        CanonicalProductAggregate aggregate,
        ResolvedReferences resolvedReferences,
        bool replaceExisting,
        CancellationToken cancellationToken)
    {
        var product = aggregate.Product;

        // 1. Create or Find ProductBrand
        Guid? brandId = resolvedReferences.BrandId;
        if (brandId == null && product.Brand != null && !string.IsNullOrWhiteSpace(product.Brand.Name))
        {
            var brandPk = Guid.NewGuid();
            var newBrand = new ProductBrand
            {
                Id = brandPk,
                TenantId = tenantId,
                Name = product.Brand.Name
            };
            _dbContext.ProductBrands.Add(newBrand);
            brandId = brandPk;

            // Log brand creation mapping
            _dbContext.MigrationImportedEntities.Add(new MigrationImportedEntity
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                MigrationJobId = migrationJobId,
                SourceTableName = "marca",
                SourcePrimaryKey = product.Brand.SourcePrimaryKey ?? Guid.NewGuid().ToString(),
                TargetTableName = "product_brands",
                TargetRecordId = brandPk.ToString(),
                ImportedAt = DateTimeOffset.UtcNow
            });
        }

        // 2. Create or Find ProductCategory
        Guid? categoryId = resolvedReferences.CategoryId;
        if (categoryId == null && product.Category != null && !string.IsNullOrWhiteSpace(product.Category.Name))
        {
            var categoryPk = Guid.NewGuid();
            var newCategory = new ProductCategory
            {
                Id = categoryPk,
                TenantId = tenantId,
                Name = product.Category.Name
            };
            _dbContext.ProductCategories.Add(newCategory);
            categoryId = categoryPk;

            // Log category creation mapping
            _dbContext.MigrationImportedEntities.Add(new MigrationImportedEntity
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                MigrationJobId = migrationJobId,
                SourceTableName = "grupo",
                SourcePrimaryKey = product.Category.SourcePrimaryKey ?? Guid.NewGuid().ToString(),
                TargetTableName = "product_categories",
                TargetRecordId = categoryPk.ToString(),
                ImportedAt = DateTimeOffset.UtcNow
            });
        }

        // 3. Serialize attributes (optical + variants info) as JSON for the Attributes column
        var attributesObj = new
        {
            OpticalAttributes = aggregate.OpticalAttributes,
            Variants = aggregate.Variants,
            OriginalEan = product.Ean
        };
        string attributesJson = JsonSerializer.Serialize(attributesObj);

        // 4. Create Product
        var productId = Guid.NewGuid();
        var targetProduct = new OticaSaas.Domain.Entities.Product
        {
            Id = productId,
            TenantId = tenantId,
            Sku = product.Sku,
            Name = product.Name,
            Description = null, // Description not present in CanonicalProduct
            BrandId = brandId,
            CategoryId = categoryId,
            CollectionId = resolvedReferences.CollectionId,
            Price = product.SalePrice,
            Cost = product.CostPrice,
            StockControl = product.StockControlled,
            ProductType = product.ProductType ?? "accessory",
            Attributes = attributesJson,
            Status = "active"
        };
        _dbContext.Products.Add(targetProduct);

        // 5. Create Variants physically if grade is present
        foreach (var variant in aggregate.Variants)
        {
            var variantId = Guid.NewGuid();
            string variantAttrJson = variant.Attributes != null && variant.Attributes.Any()
                ? JsonSerializer.Serialize(variant.Attributes)
                : string.Empty;

            var targetVariant = new ProductVariant
            {
                Id = variantId,
                TenantId = tenantId,
                ProductId = productId,
                Sku = variant.Sku ?? string.Empty,
                Ean = string.IsNullOrWhiteSpace(variant.Barcode) ? null : variant.Barcode.Trim(),
                Color = variant.Color,
                Size = variant.Size,
                Attributes = variantAttrJson,
                IsActive = true
            };
            _dbContext.ProductVariants.Add(targetVariant);

            // Log Variant mapping
            _dbContext.MigrationImportedEntities.Add(new MigrationImportedEntity
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                MigrationJobId = migrationJobId,
                SourceTableName = "produto_grade",
                SourcePrimaryKey = variant.SourcePrimaryKey,
                TargetTableName = "product_variants",
                TargetRecordId = variantId.ToString(),
                ImportedAt = DateTimeOffset.UtcNow
            });

            // Create Barcode for Variant if EAN is present
            if (!string.IsNullOrWhiteSpace(variant.Barcode))
            {
                var barcodeId = Guid.NewGuid();
                var variantBarcode = new ProductBarcode
                {
                    Id = barcodeId,
                    TenantId = tenantId,
                    ProductId = productId,
                    ProductVariantId = variantId,
                    Barcode = variant.Barcode.Trim(),
                    IsPrimary = true,
                    Type = "ean"
                };
                _dbContext.ProductBarcodes.Add(variantBarcode);

                _dbContext.MigrationImportedEntities.Add(new MigrationImportedEntity
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    MigrationJobId = migrationJobId,
                    SourceTableName = "produto_grade",
                    SourcePrimaryKey = variant.SourcePrimaryKey,
                    TargetTableName = "product_barcodes",
                    TargetRecordId = barcodeId.ToString(),
                    ImportedAt = DateTimeOffset.UtcNow
                });
            }

            // Create StockBalance for Variant
            var varBalanceId = Guid.NewGuid();
            var varBalance = new StockBalance
            {
                Id = varBalanceId,
                TenantId = tenantId,
                BranchId = targetBranchId,
                ProductId = productId,
                ProductVariantId = variantId,
                PhysicalQuantity = 0,
                Status = "active"
            };
            _dbContext.StockBalances.Add(varBalance);

            _dbContext.MigrationImportedEntities.Add(new MigrationImportedEntity
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                MigrationJobId = migrationJobId,
                SourceTableName = "produto_grade",
                SourcePrimaryKey = variant.SourcePrimaryKey,
                TargetTableName = "stock_balances",
                TargetRecordId = varBalanceId.ToString(),
                ImportedAt = DateTimeOffset.UtcNow
            });
        }

        // 6. Create Base ProductBarcode if Ean is present and no variants were created
        if (!string.IsNullOrWhiteSpace(product.Ean) && !aggregate.Variants.Any())
        {
            var barcodeId = Guid.NewGuid();
            var targetBarcode = new ProductBarcode
            {
                Id = barcodeId,
                TenantId = tenantId,
                ProductId = productId,
                Barcode = product.Ean,
                IsPrimary = true,
                Type = "ean"
            };
            _dbContext.ProductBarcodes.Add(targetBarcode);

            // Log barcode creation mapping
            _dbContext.MigrationImportedEntities.Add(new MigrationImportedEntity
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                MigrationJobId = migrationJobId,
                SourceTableName = "tab_produtos_audit",
                SourcePrimaryKey = product.SourcePrimaryKey,
                TargetTableName = "product_barcodes",
                TargetRecordId = barcodeId.ToString(),
                ImportedAt = DateTimeOffset.UtcNow
            });
        }

        // 7. Create Base StockBalance if no variants exist
        if (!aggregate.Variants.Any())
        {
            var balanceId = Guid.NewGuid();
            var initialStockBalance = new StockBalance
            {
                Id = balanceId,
                TenantId = tenantId,
                BranchId = targetBranchId,
                ProductId = productId,
                PhysicalQuantity = 0,
                Status = "active"
            };
            _dbContext.StockBalances.Add(initialStockBalance);

            _dbContext.MigrationImportedEntities.Add(new MigrationImportedEntity
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                MigrationJobId = migrationJobId,
                SourceTableName = "tab_produtos_audit",
                SourcePrimaryKey = product.SourcePrimaryKey,
                TargetTableName = "stock_balances",
                TargetRecordId = balanceId.ToString(),
                ImportedAt = DateTimeOffset.UtcNow
            });
        }

        // 8. Calculate business hash
        var variantsSnapshot = aggregate.Variants.Select(v => {
            string variantSnapshotAttr = v.Attributes != null && v.Attributes.Any()
                ? JsonSerializer.Serialize(v.Attributes)
                : string.Empty;

            return new VariantBusinessHashSnapshot(
                SourceIdentity: v.SourcePrimaryKey,
                Sku: v.Sku ?? string.Empty,
                Ean: v.Barcode,
                Color: v.Color,
                Size: v.Size,
                Attributes: variantSnapshotAttr,
                IsActive: true
            );
        }).ToList();

        var hashSnapshot = new ProductBusinessHashSnapshot(
            Version: 1,
            Name: product.Name,
            Sku: product.Sku,
            Description: null,
            Price: product.SalePrice,
            Cost: product.CostPrice,
            BrandId: brandId?.ToString(),
            CategoryId: categoryId?.ToString(),
            CollectionId: resolvedReferences.CollectionId?.ToString(),
            ProductType: product.ProductType ?? "accessory",
            StockControl: product.StockControlled,
            IsActive: true,
            Attributes: attributesJson,
            Variants: variantsSnapshot
        );

        string businessHash = _hashCalculator.Calculate(hashSnapshot);

        // 9. Log product tracking relationship (with versioned hash in EntityType)
        var importedEntity = new MigrationImportedEntity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            MigrationJobId = migrationJobId,
            SourceTableName = "tab_produtos_audit",
            SourcePrimaryKey = product.SourcePrimaryKey,
            TargetTableName = "products",
            TargetRecordId = productId.ToString(),
            EntityType = $"ProductBusinessHash:v1:{businessHash}",
            ImportedAt = DateTimeOffset.UtcNow
        };
        _dbContext.MigrationImportedEntities.Add(importedEntity);

        return new PromotionResult(
            Success: true,
            TargetProductId: productId,
            Message: "Produto promovido com sucesso."
        );
    }
}
