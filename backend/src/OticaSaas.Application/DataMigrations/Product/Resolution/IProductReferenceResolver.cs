using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Product.Canonical;

namespace OticaSaas.Application.DataMigrations.Product.Resolution;

public record ResolvedReferences(
    Guid? BrandId,
    Guid? CategoryId,
    Guid? CollectionId);

public interface IProductReferenceResolver
{
    Task<ResolvedReferences> ResolveReferencesAsync(
        Guid tenantId,
        CanonicalProduct product,
        CancellationToken cancellationToken);
}
