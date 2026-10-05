using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Application.Services.Purchases
{
    public class PrepareReceiptItemQuantityDto
    {
        public Guid InvoiceItemId { get; set; }
        public decimal QuantityToPrepare { get; set; }
    }

    public interface IPrepareReceiptService
    {
        Task<PurchaseReceipt> PrepareReceiptAsync(
            Guid tenantId,
            Guid invoiceId,
            List<PrepareReceiptItemQuantityDto>? itemsToPrepare,
            Guid userId,
            CancellationToken cancellationToken);
    }
}
