using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases
{
    public sealed class SupplierResolutionService : ISupplierResolutionService
    {
        private readonly AppDbContext _db;
        private readonly ISupplierCandidateService _candidateService;

        public SupplierResolutionService(AppDbContext db, ISupplierCandidateService candidateService)
        {
            _db = db;
            _candidateService = candidateService;
        }

        public async Task<SupplierResolutionResult> ResolveSupplierAsync(
            Guid tenantId,
            Guid branchId,
            string cnpj,
            string name,
            string? ie,
            string? address,
            Guid userId,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(cnpj))
            {
                throw new ArgumentException("CNPJ must be specified for supplier resolution.");
            }

            // 1. Check if CNPJ is already an active registered Supplier
            var existingSupplier = await _db.Suppliers
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Document == cnpj && s.DeletedAt == null, cancellationToken);

            if (existingSupplier != null)
            {
                return new SupplierResolutionResult(existingSupplier.Id, null, true);
            }

            // 2. If not, check if a SupplierCandidate exists or create one
            var existingCandidate = await _db.SupplierCandidates
                .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Cnpj == cnpj, cancellationToken);

            if (existingCandidate != null)
            {
                if (existingCandidate.Status == "APPROVED")
                {
                    // Race condition fallback: candidate is approved but Supplier entity search might have been out of sync
                    var supplier = await _db.Suppliers
                        .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Document == cnpj, cancellationToken);
                    if (supplier != null)
                    {
                        return new SupplierResolutionResult(supplier.Id, existingCandidate.Id, true);
                    }
                }
                return new SupplierResolutionResult(null, existingCandidate.Id, false);
            }

            // Create new candidate in database with status PENDING_REVIEW
            var candidate = await _candidateService.CreateCandidateAsync(
                tenantId,
                branchId,
                cnpj,
                name,
                ie,
                address,
                userId,
                cancellationToken);

            return new SupplierResolutionResult(null, candidate.Id, false);
        }
    }
}
