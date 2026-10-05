using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Product.Canonical;

namespace OticaSaas.Application.DataMigrations.Product.Deduplication;

public record ProductDeduplicationResult(
    string Action, // "Insert", "Update", "Skip", "ManualReview"
    Guid? ExistingId,
    string MatchCriteria, // "SKU", "EAN", "None"
    string Message);

public interface IProductDeduplicationService
{
    Task<ProductDeduplicationResult> DeduplicateAsync(
        Guid tenantId,
        CanonicalProduct product,
        CancellationToken cancellationToken);
}
