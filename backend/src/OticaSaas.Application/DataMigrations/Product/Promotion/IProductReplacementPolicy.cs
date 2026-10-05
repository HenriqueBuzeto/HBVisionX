using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Product.Promotion;

public interface IProductReplacementPolicy
{
    Task CheckReplacementSafetyAsync(
        Guid tenantId,
        Guid branchId,
        string sourcePrimaryKey,
        CancellationToken cancellationToken);
}
