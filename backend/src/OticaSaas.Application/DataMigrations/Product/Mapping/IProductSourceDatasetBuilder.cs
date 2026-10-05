using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Product.Mapping;

public record RawProductDatasetRow(
    string ProductPrimaryKey,
    Dictionary<string, object?> RawFields,
    List<Dictionary<string, object?>> RawVariants,
    List<Dictionary<string, object?>> RawLots,
    List<Dictionary<string, object?>> RawStockMovements);

public interface IProductSourceDatasetBuilder
{
    Task<List<RawProductDatasetRow>> BuildSourceDatasetAsync(
        string connectionString,
        int? limit,
        CancellationToken cancellationToken);
}
