using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases
{
    public sealed class SupplierInvoiceAuditService : ISupplierInvoiceAuditService
    {
        private readonly AppDbContext _db;

        public SupplierInvoiceAuditService(AppDbContext db)
        {
            _db = db;
        }

        public async Task LogStatusTransitionAsync(
            Guid tenantId,
            Guid invoiceId,
            string previousStatus,
            string nextStatus,
            Guid userId,
            string? reason,
            CancellationToken cancellationToken)
        {
            var history = new SupplierInvoiceStatusHistory
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                SupplierInvoiceId = invoiceId,
                PreviousStatus = previousStatus,
                NextStatus = nextStatus,
                ChangedBy = userId,
                ChangedAt = DateTimeOffset.UtcNow,
                Reason = reason,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedBy = userId
            };

            _db.SupplierInvoiceStatusHistories.Add(history);
            await _db.SaveChangesAsync(cancellationToken);
        }
    }
}
