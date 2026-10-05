using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Sales.Canonical;

namespace OticaSaas.Application.DataMigrations.Sales.Resolution;

public record ResolvedReferenceResult(
    string? ResolvedCustomerId,
    string? ResolvedSellerId,
    string? ResolvedBranchId,
    bool CustomerResolved,
    bool SellerResolved,
    bool BranchResolved,
    bool IsAnonymousCustomer);

public interface ISalesReferenceResolver
{
    Task<ResolvedReferenceResult> ResolveReferencesAsync(
        CanonicalSaleAggregate aggregate,
        string tenantId,
        CancellationToken cancellationToken);

    Task<(string? ProductId, string? VariantId, bool ProductResolved, bool VariantResolved)> ResolveItemReferencesAsync(
        CanonicalSaleItem item,
        string tenantId,
        CancellationToken cancellationToken);
}
