using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases
{
    public interface ISupplierInvoiceDivergenceService
    {
        Task RunBilateralDivergenceEngineAsync(Guid tenantId, Guid invoiceId, Guid purchaseOrderId, CancellationToken cancellationToken);
        Task ResolveDivergenceAsync(Guid tenantId, Guid divergenceId, string resolutionType, string reason, Guid userId, CancellationToken cancellationToken);
    }
}
