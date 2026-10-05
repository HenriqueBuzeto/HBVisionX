using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Product.Canonical;

namespace OticaSaas.Application.DataMigrations.Product.Validation;

public record ProductValidationError(
    string PropertyName,
    string ErrorCode,
    string ErrorMessage,
    int? MaxLength,
    int? ActualLength,
    string OriginalValueMasked,
    string SuggestedAction,
    string Severity = "error");

public record ProductValidationResult(
    bool IsValid,
    List<ProductValidationError> Errors);

public interface IProductMigrationValidator
{
    Task<ProductValidationResult> ValidateProductAsync(
        CanonicalProduct product,
        CancellationToken cancellationToken);

    Task<ProductValidationResult> ValidateAggregateAsync(
        CanonicalProductAggregate aggregate,
        CancellationToken cancellationToken);
}
