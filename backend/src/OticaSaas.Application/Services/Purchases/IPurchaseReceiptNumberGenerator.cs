using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases;

public interface IPurchaseReceiptNumberGenerator
{
    Task<string> GenerateReceiptNumberAsync(Guid tenantId, Guid branchId, int year, CancellationToken cancellationToken);
}
