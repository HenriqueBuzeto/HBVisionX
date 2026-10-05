using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Product.Canonical;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Product.Resolution;

public sealed class ProductReferenceResolver : IProductReferenceResolver
{
    private readonly AppDbContext _dbContext;

    public ProductReferenceResolver(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ResolvedReferences> ResolveReferencesAsync(
        Guid tenantId,
        CanonicalProduct product,
        CancellationToken cancellationToken)
    {
        Guid? brandId = null;
        Guid? categoryId = null;
        Guid? collectionId = null;

        // 1. Resolve Brand
        if (product.Brand != null && !string.IsNullOrWhiteSpace(product.Brand.Name))
        {
            var cleanBrand = NormalizeName(product.Brand.Name);
            var brands = await _dbContext.ProductBrands
                .Where(b => b.TenantId == tenantId)
                .ToListAsync(cancellationToken);

            var matchedBrand = brands.FirstOrDefault(b => NormalizeName(b.Name) == cleanBrand);
            if (matchedBrand != null)
            {
                brandId = matchedBrand.Id;
            }
        }

        // 2. Resolve Category (Grupo)
        if (product.Category != null && !string.IsNullOrWhiteSpace(product.Category.Name))
        {
            var cleanCategory = NormalizeName(product.Category.Name);
            var categories = await _dbContext.ProductCategories
                .Where(c => c.TenantId == tenantId)
                .ToListAsync(cancellationToken);

            var matchedCategory = categories.FirstOrDefault(c => NormalizeName(c.Name) == cleanCategory);
            if (matchedCategory != null)
            {
                categoryId = matchedCategory.Id;
            }
        }

        // 3. Resolve Collection (Coleção)
        if (product.Collection != null && !string.IsNullOrWhiteSpace(product.Collection.Name))
        {
            var cleanCollection = NormalizeName(product.Collection.Name);
            var collections = await _dbContext.ProductCollections
                .Where(c => c.TenantId == tenantId)
                .ToListAsync(cancellationToken);

            var matchedCollection = collections.FirstOrDefault(c => NormalizeName(c.Name) == cleanCollection);
            if (matchedCollection != null)
            {
                collectionId = matchedCollection.Id;
            }
        }

        return new ResolvedReferences(brandId, categoryId, collectionId);
    }

    private static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return string.Empty;
        // Remove spaces, dashes, special characters and lowercase for match comparison
        return Regex.Replace(name.ToLowerInvariant(), @"[^a-z0-9]", "");
    }
}
