using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Product.Canonical;
using OticaSaas.Application.DataMigrations.Product.Resolution;

namespace OticaSaas.Application.DataMigrations.Product.Promotion;

public record PromotionResult(
    bool Success,
    Guid? TargetProductId,
    string Message);

public interface IProductPromotionService
{
    Task<PromotionResult> PromoteProductAsync(
        Guid tenantId,
        Guid targetBranchId,
        Guid migrationJobId,
        CanonicalProductAggregate aggregate,
        ResolvedReferences resolvedReferences,
        bool replaceExisting,
        CancellationToken cancellationToken);
}
