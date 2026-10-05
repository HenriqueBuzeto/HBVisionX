using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases
{
    public interface ISupplierInvoiceStorageCoordinator
    {
        Task PromoteStorageAsync(Guid tenantId, Guid jobId, Guid invoiceId, Guid userId, CancellationToken cancellationToken);
    }
}
