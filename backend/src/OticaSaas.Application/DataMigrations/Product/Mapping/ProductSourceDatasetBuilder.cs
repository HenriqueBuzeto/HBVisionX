using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Product.Mapping;

public sealed class ProductSourceDatasetBuilder : IProductSourceDatasetBuilder
{
    public async Task<List<RawProductDatasetRow>> BuildSourceDatasetAsync(
        string connectionString,
        int? limit,
        CancellationToken cancellationToken)
    {
        IProductSourceDatasetBuilder concreteBuilder;

        // Choose concrete builder depending on connection string attributes
        if (connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase) || 
            connectionString.Contains("Port=", StringComparison.OrdinalIgnoreCase) ||
            connectionString.Contains("Username=", StringComparison.OrdinalIgnoreCase))
        {
            concreteBuilder = new PostgresProductSourceDatasetBuilder();
        }
        else
        {
            concreteBuilder = new SqliteProductSourceDatasetBuilder();
        }

        return await concreteBuilder.BuildSourceDatasetAsync(connectionString, limit, cancellationToken);
    }
}
