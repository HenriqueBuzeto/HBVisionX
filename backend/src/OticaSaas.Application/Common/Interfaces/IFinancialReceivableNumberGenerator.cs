using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Common.Interfaces;

public interface IFinancialReceivableNumberGenerator
{
    Task<string> GenerateNumberAsync(Guid tenantId, Guid branchId, int year, CancellationToken cancellationToken);
}
