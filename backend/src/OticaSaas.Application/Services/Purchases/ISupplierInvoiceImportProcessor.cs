using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases
{
    public interface ISupplierInvoiceImportProcessor
    {
        Task ProcessJobAsync(Guid tenantId, Guid jobId, Guid userId, CancellationToken cancellationToken);
    }
}
