using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Quotes;

public interface IQuoteNumberGenerator
{
    Task<string> GenerateNumberAsync(Guid tenantId, Guid branchId, int year, CancellationToken cancellationToken);
}
