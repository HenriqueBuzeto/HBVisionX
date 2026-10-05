using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases;

public interface IPurchaseReceiptReversalService
{
    Task ReverseReceiptAsync(Guid receiptId, Guid userId, string reason, CancellationToken cancellationToken);
}
