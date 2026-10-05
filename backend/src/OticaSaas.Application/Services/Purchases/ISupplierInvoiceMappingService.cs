using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases
{
    public interface ISupplierInvoiceMappingService
    {
        Task MapInvoiceItemsAsync(Guid tenantId, Guid invoiceId, CancellationToken cancellationToken);
        Task ApproveMappingAsync(Guid tenantId, Guid itemId, Guid productId, Guid? productVariantId, decimal conversionFactor, Guid userId, CancellationToken cancellationToken);
        Task InvalidateMappingAsync(Guid tenantId, Guid mappingId, Guid userId, string reason, CancellationToken cancellationToken);
    }
}
