using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Application.Services.Purchases
{
    public interface ISupplierInvoicePersistenceService
    {
        Task<SupplierInvoice> PersistInvoiceAsync(
            Guid tenantId,
            Guid branchId,
            ParsedNfe parsedNfe,
            string xmlHash,
            Guid? originalXmlFileId,
            SupplierResolutionResult supplierResolution,
            Guid userId,
            CancellationToken cancellationToken);
    }
}
