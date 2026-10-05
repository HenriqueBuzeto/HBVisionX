using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases
{
    public interface IPurchaseEfectivationService
    {
        Task PostReconciliationAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedVersion,
            Guid userId,
            string idempotencyKey,
            CancellationToken cancellationToken);

        Task ReverseReconciliationAsync(
            Guid tenantId,
            Guid reconciliationId,
            long expectedVersion,
            string reason,
            Guid userId,
            CancellationToken cancellationToken);
    }
}
