using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Product.Canonical;

namespace OticaSaas.Application.DataMigrations.Product.Mapping;

public interface IProductCanonicalMapper
{
    Task<CanonicalProduct> MapToCanonicalAsync(
        RawProductDatasetRow row,
        CancellationToken cancellationToken);

    Task<CanonicalProductAggregate> MapToAggregateAsync(
        RawProductDatasetRow row,
        CancellationToken cancellationToken);
}
