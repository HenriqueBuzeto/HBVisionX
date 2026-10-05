using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Product.Canonical;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Product.Deduplication;

public sealed class ProductDeduplicationService : IProductDeduplicationService
{
    private readonly AppDbContext _dbContext;

    public ProductDeduplicationService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ProductDeduplicationResult> DeduplicateAsync(
        Guid tenantId,
        CanonicalProduct product,
        CancellationToken cancellationToken)
    {
        // 1. Check SKU match under Tenant scope
        Guid? skuMatchedProductId = null;
        if (!string.IsNullOrWhiteSpace(product.Sku))
        {
            var matchedProduct = await _dbContext.Products
                .Where(p => p.TenantId == tenantId && p.Sku == product.Sku)
                .Select(p => new { p.Id })
                .FirstOrDefaultAsync(cancellationToken);

            if (matchedProduct != null)
            {
                skuMatchedProductId = matchedProduct.Id;
            }
        }

        // 2. Check EAN match under Tenant scope
        Guid? eanMatchedProductId = null;
        if (!string.IsNullOrWhiteSpace(product.Ean))
        {
            var matchedBarcode = await _dbContext.ProductBarcodes
                .Include(b => b.Product)
                .Where(b => b.Product != null && b.Product.TenantId == tenantId && b.Barcode == product.Ean)
                .Select(b => new { b.ProductId })
                .FirstOrDefaultAsync(cancellationToken);

            if (matchedBarcode != null)
            {
                eanMatchedProductId = matchedBarcode.ProductId;
            }
        }

        // 3. Evaluate matching outcomes
        if (skuMatchedProductId.HasValue && eanMatchedProductId.HasValue)
        {
            if (skuMatchedProductId.Value != eanMatchedProductId.Value)
            {
                return new ProductDeduplicationResult(
                    Action: "ManualReview",
                    ExistingId: null,
                    MatchCriteria: "Conflict",
                    Message: "MIG-PROD-005: SKU e EAN apontam para produtos diferentes no tenant."
                );
            }

            return new ProductDeduplicationResult(
                Action: "Update",
                ExistingId: skuMatchedProductId.Value,
                MatchCriteria: "SKU and EAN",
                Message: "Product matches existing ID on both SKU and EAN"
            );
        }

        if (skuMatchedProductId.HasValue)
        {
            return new ProductDeduplicationResult(
                Action: "Update",
                ExistingId: skuMatchedProductId.Value,
                MatchCriteria: "SKU",
                Message: "Product matches existing ID on SKU"
            );
        }

        if (eanMatchedProductId.HasValue)
        {
            return new ProductDeduplicationResult(
                Action: "Update",
                ExistingId: eanMatchedProductId.Value,
                MatchCriteria: "EAN",
                Message: "Product matches existing ID on EAN/Barcode"
            );
        }

        return new ProductDeduplicationResult(
            Action: "Insert",
            ExistingId: null,
            MatchCriteria: "None",
            Message: "No duplicate product found. Safe to insert."
        );
    }
}
