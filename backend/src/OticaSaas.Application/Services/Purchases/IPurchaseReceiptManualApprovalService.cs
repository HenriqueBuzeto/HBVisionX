using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases;

public interface IPurchaseReceiptManualApprovalService
{
    Task RequestApprovalAsync(Guid receiptId, Guid userId, string reason, CancellationToken cancellationToken);
    Task ApproveAsync(Guid receiptId, Guid userId, string reason, CancellationToken cancellationToken);
    Task RejectAsync(Guid receiptId, Guid userId, string reason, CancellationToken cancellationToken);
}
