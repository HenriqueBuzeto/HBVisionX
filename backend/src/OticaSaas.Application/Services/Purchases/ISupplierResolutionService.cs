using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases
{
    public sealed class SupplierResolutionResult
    {
        public Guid? SupplierId { get; }
        public Guid? SupplierCandidateId { get; }
        public bool IsApproved { get; }

        public SupplierResolutionResult(Guid? supplierId, Guid? supplierCandidateId, bool isApproved)
        {
            SupplierId = supplierId;
            SupplierCandidateId = supplierCandidateId;
            IsApproved = isApproved;
        }
    }

    public interface ISupplierResolutionService
    {
        Task<SupplierResolutionResult> ResolveSupplierAsync(
            Guid tenantId,
            Guid branchId,
            string cnpj,
            string name,
            string? ie,
            string? address,
            Guid userId,
            CancellationToken cancellationToken);
    }
}
