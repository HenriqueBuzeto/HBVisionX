using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Product.Promotion;

public sealed class ProductReplacementPolicy : IProductReplacementPolicy
{
    public Task CheckReplacementSafetyAsync(
        Guid tenantId,
        Guid branchId,
        string sourcePrimaryKey,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
