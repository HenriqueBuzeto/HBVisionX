using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Application.Services.Purchases;

public interface IPurchaseReceiptToleranceService
{
    Task<PurchaseReceiptTolerancePolicy?> ResolvePolicyAsync(
        Guid tenantId,
        Guid? branchId,
        Guid? supplierId,
        Guid? categoryId,
        Guid? productId,
        CancellationToken cancellationToken);

    Task EvaluateAndCreateExceptionsAsync(
        Guid receiptId,
        Guid userId,
        CancellationToken cancellationToken);
}
