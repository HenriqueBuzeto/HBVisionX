using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Application.Services.Purchases
{
    public interface ISupplierCandidateService
    {
        Task<SupplierCandidate> CreateCandidateAsync(Guid tenantId, Guid branchId, string cnpj, string name, string? ie, string? address, Guid userId, CancellationToken cancellationToken);
        Task ApproveCandidateAsync(Guid tenantId, Guid candidateId, Guid userId, CancellationToken cancellationToken);
        Task RejectCandidateAsync(Guid tenantId, Guid candidateId, Guid userId, CancellationToken cancellationToken);
    }
}
