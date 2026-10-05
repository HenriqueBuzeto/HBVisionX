using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases;

public interface IPurchaseReceiptPostingService
{
    Task PostReceiptAsync(Guid receiptId, Guid userId, CancellationToken cancellationToken);
}
