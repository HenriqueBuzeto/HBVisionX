using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Sales.Canonical;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Sales.Resolution;

public sealed class SalesReferenceResolver : ISalesReferenceResolver
{
    private readonly AppDbContext _dbContext;

    public SalesReferenceResolver(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ResolvedReferenceResult> ResolveReferencesAsync(
        CanonicalSaleAggregate aggregate,
        string tenantId,
        CancellationToken cancellationToken)
    {
        var tenantGuid = Guid.Parse(tenantId);
        bool customerResolved = false;
        string? resolvedCustomerId = null;
        bool isAnonymous = false;

        // Resolve customer
        var customerRef = aggregate.Sale.CustomerReference;
        if (string.IsNullOrEmpty(customerRef) || customerRef == "0" || customerRef == "ANONYMOUS_CUSTOMER")
        {
            // Resolve anonymous customer idempotently
            var anonMapping = await _dbContext.MigrationImportedEntities
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.TenantId == tenantGuid &&
                                          m.SourceTableName == "cliente" &&
                                          m.SourcePrimaryKey == "ANONYMOUS_CUSTOMER", cancellationToken);

            if (anonMapping != null)
            {
                resolvedCustomerId = anonMapping.EntityId.ToString();
                customerResolved = true;
                isAnonymous = true;
            }
        }
        else
        {
            var mapping = await _dbContext.MigrationImportedEntities
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.TenantId == tenantGuid &&
                                          m.SourceTableName == "cliente" &&
                                          m.SourcePrimaryKey == customerRef, cancellationToken);
            if (mapping != null)
            {
                resolvedCustomerId = mapping.EntityId.ToString();
                customerResolved = true;
            }
        }

        // Resolve seller
        bool sellerResolved = false;
        string? resolvedSellerId = null;
        var sellerRef = aggregate.Sale.SellerReference;
        if (!string.IsNullOrEmpty(sellerRef))
        {
            var mapping = await _dbContext.MigrationImportedEntities
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.TenantId == tenantGuid &&
                                          m.SourceTableName == "vendedor" &&
                                          m.SourcePrimaryKey == sellerRef, cancellationToken);
            if (mapping != null)
            {
                resolvedSellerId = mapping.EntityId.ToString();
                sellerResolved = true;
            }
        }

        // Resolve branch
        bool branchResolved = false;
        string? resolvedBranchId = null;
        var branchRef = aggregate.Sale.BranchCandidate;
        if (!string.IsNullOrEmpty(branchRef))
        {
            var mapping = await _dbContext.MigrationImportedEntities
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.TenantId == tenantGuid &&
                                          m.SourceTableName == "filial" &&
                                          m.SourcePrimaryKey == branchRef, cancellationToken);
            if (mapping != null)
            {
                resolvedBranchId = mapping.EntityId.ToString();
                branchResolved = true;
            }
        }

        return new ResolvedReferenceResult(
            ResolvedCustomerId: resolvedCustomerId,
            ResolvedSellerId: resolvedSellerId,
            ResolvedBranchId: resolvedBranchId,
            CustomerResolved: customerResolved,
            SellerResolved: sellerResolved,
            BranchResolved: branchResolved,
            IsAnonymousCustomer: isAnonymous
        );
    }

    public async Task<(string? ProductId, string? VariantId, bool ProductResolved, bool VariantResolved)> ResolveItemReferencesAsync(
        CanonicalSaleItem item,
        string tenantId,
        CancellationToken cancellationToken)
    {
        var tenantGuid = Guid.Parse(tenantId);
        bool productResolved = false;
        string? resolvedProductId = null;
        bool variantResolved = false;
        string? resolvedVariantId = null;

        // Resolve product
        var productMapping = await _dbContext.MigrationImportedEntities
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.TenantId == tenantGuid &&
                                      m.SourceTableName == "produto" &&
                                      m.SourcePrimaryKey == item.SourceProductKey, cancellationToken);
        if (productMapping != null)
        {
            resolvedProductId = productMapping.EntityId.ToString();
            productResolved = true;
        }

        // Resolve variant if grade_id is provided
        if (!string.IsNullOrEmpty(item.SourceVariantKey))
        {
            var variantMapping = await _dbContext.MigrationImportedEntities
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.TenantId == tenantGuid &&
                                          m.SourceTableName == "produto_grade" &&
                                          m.SourcePrimaryKey == item.SourceVariantKey, cancellationToken);
            if (variantMapping != null)
            {
                resolvedVariantId = variantMapping.EntityId.ToString();
                variantResolved = true;
            }
        }
        else
        {
            // If no grade is expected, variant resolution is considered true (not applicable)
            variantResolved = true;
        }

        return (resolvedProductId, resolvedVariantId, productResolved, variantResolved);
    }
}
