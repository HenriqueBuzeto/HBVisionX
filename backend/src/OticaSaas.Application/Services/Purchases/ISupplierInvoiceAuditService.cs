using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases
{
    public interface ISupplierInvoiceAuditService
    {
        Task LogStatusTransitionAsync(
            Guid tenantId,
            Guid invoiceId,
            string previousStatus,
            string nextStatus,
            Guid userId,
            string? reason,
            CancellationToken cancellationToken);
    }
}
