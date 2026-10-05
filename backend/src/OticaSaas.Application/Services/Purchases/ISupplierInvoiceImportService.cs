using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases
{
    public interface ISupplierInvoiceImportService
    {
        Task<Guid> SubmitImportJobAsync(
            Guid tenantId,
            Guid branchId,
            Guid userId,
            string fileName,
            long contentLength,
            Stream fileStream,
            string idempotencyKey,
            CancellationToken cancellationToken);
    }
}
