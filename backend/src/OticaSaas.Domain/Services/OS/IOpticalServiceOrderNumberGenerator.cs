using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Domain.Services.OS;

public interface IOpticalServiceOrderNumberGenerator
{
    Task<string> GenerateNextNumberAsync(Guid tenantId, Guid branchId, int year, CancellationToken cancellationToken = default);
}
