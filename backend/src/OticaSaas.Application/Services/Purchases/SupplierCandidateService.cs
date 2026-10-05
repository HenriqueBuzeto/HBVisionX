using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases
{
    public class SupplierCandidateService : ISupplierCandidateService
    {
        private readonly AppDbContext _context;

        public SupplierCandidateService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<SupplierCandidate> CreateCandidateAsync(Guid tenantId, Guid branchId, string cnpj, string name, string? ie, string? address, Guid userId, CancellationToken cancellationToken)
        {
            // Check if active candidate already exists
            var existing = await _context.SupplierCandidates
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Cnpj == cnpj, cancellationToken);

            if (existing != null)
            {
                return existing;
            }

            var candidate = new SupplierCandidate
            {
                TenantId = tenantId,
                Cnpj = cnpj,
                Name = name,
                StateRegistration = ie,
                Address = address,
                Status = "PENDING_REVIEW",
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedBy = userId
            };

            _context.SupplierCandidates.Add(candidate);
            await _context.SaveChangesAsync(cancellationToken);

            return candidate;
        }

        public async Task ApproveCandidateAsync(Guid tenantId, Guid candidateId, Guid userId, CancellationToken cancellationToken)
        {
            var candidate = await _context.SupplierCandidates
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == candidateId, cancellationToken);

            if (candidate == null)
            {
                throw new ArgumentException("Candidato não encontrado.");
            }

            if (candidate.Status != "PENDING_REVIEW")
            {
                throw new InvalidOperationException($"Candidato já está com status '{candidate.Status}'.");
            }

            if (candidate.CreatedBy == userId)
            {
                throw new InvalidOperationException("Auto-aprovação não é permitida para candidatos criados pelo mesmo usuário.");
            }

            candidate.Status = "APPROVED";
            candidate.ApprovedBy = userId;
            candidate.ApprovedAt = DateTimeOffset.UtcNow;
            candidate.UpdatedAt = DateTimeOffset.UtcNow;
            candidate.UpdatedBy = userId;

            // Create actual supplier in database
            var supplier = new Supplier
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = candidate.Name,
                Document = candidate.Cnpj,
                StateRegistration = candidate.StateRegistration,
                Address = candidate.Address,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedBy = userId
            };

            _context.Suppliers.Add(supplier);

            // Update any pending supplier invoices linking them from candidate to approved supplier ID
            var pendingInvoices = await _context.SupplierInvoices
                .Where(x => x.TenantId == tenantId && x.SupplierCandidateId == candidate.Id)
                .ToListAsync(cancellationToken);

            foreach (var invoice in pendingInvoices)
            {
                invoice.SupplierId = supplier.Id;
                invoice.SupplierCandidateId = candidate.Id; // Preserve original CandidateId reference historically
                invoice.UpdatedAt = DateTimeOffset.UtcNow;
                invoice.UpdatedBy = userId;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task RejectCandidateAsync(Guid tenantId, Guid candidateId, Guid userId, CancellationToken cancellationToken)
        {
            var candidate = await _context.SupplierCandidates
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == candidateId, cancellationToken);

            if (candidate == null)
            {
                throw new ArgumentException("Candidato não encontrado.");
            }

            if (candidate.Status != "PENDING_REVIEW")
            {
                throw new InvalidOperationException($"Candidato já está com status '{candidate.Status}'.");
            }

            candidate.Status = "REJECTED";
            candidate.UpdatedAt = DateTimeOffset.UtcNow;
            candidate.UpdatedBy = userId;

            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
