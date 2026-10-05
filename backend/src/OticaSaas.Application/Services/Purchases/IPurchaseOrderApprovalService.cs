using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases;

public interface IPurchaseOrderApprovalService
{
    Task SubmitForApprovalAsync(Guid orderId, Guid userId, CancellationToken cancellationToken);
    Task ApproveAsync(Guid orderId, Guid userId, string? reason, CancellationToken cancellationToken);
    Task RejectAsync(Guid orderId, Guid userId, string reason, CancellationToken cancellationToken);
    Task ReturnForCorrectionAsync(Guid orderId, Guid userId, string reason, CancellationToken cancellationToken);
}
