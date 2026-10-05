using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases
{
    public sealed class SupplierInvoiceStorageCoordinator : ISupplierInvoiceStorageCoordinator
    {
        private readonly AppDbContext _db;
        private readonly INfeStorageService _storageService;

        public SupplierInvoiceStorageCoordinator(AppDbContext db, INfeStorageService storageService)
        {
            _db = db;
            _storageService = storageService;
        }

        public async Task PromoteStorageAsync(Guid tenantId, Guid jobId, Guid invoiceId, Guid userId, CancellationToken cancellationToken)
        {
            var job = await _db.SupplierInvoiceImportJobs
                .FirstOrDefaultAsync(j => j.TenantId == tenantId && j.Id == jobId, cancellationToken);

            if (job == null)
            {
                throw new ArgumentException($"Import job with ID {jobId} not found.");
            }

            // 1. Transition job to DATABASE_COMMITTED
            job.Status = "DATABASE_COMMITTED";
            await _db.SaveChangesAsync(cancellationToken);

            try
            {
                if (string.IsNullOrEmpty(job.TemporaryStorageKey))
                {
                    throw new InvalidOperationException("No temporary storage key defined on job.");
                }

                // 2. Promote the temporary file to final folder in storage
                string finalKey = await _storageService.PromoteToFinalAsync(tenantId, job.TemporaryStorageKey, cancellationToken);

                // 3. Create the SupplierInvoiceXmlFile record in PostgreSQL
                var xmlFile = new SupplierInvoiceXmlFile
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = job.BranchId,
                    SupplierInvoiceId = invoiceId,
                    ImportJobId = job.Id,
                    StorageProvider = "LOCAL",
                    StorageKey = finalKey,
                    ContentType = "application/xml",
                    Size = job.ContentLength,
                    Hash = job.XmlHash,
                    OriginalFileName = job.OriginalFileName,
                    UploadedAt = DateTimeOffset.UtcNow,
                    UploadedBy = userId,
                    IsOriginal = true,
                    RetentionStatus = "ACTIVE",
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId,
                    UpdatedAt = DateTimeOffset.UtcNow,
                    UpdatedBy = userId,
                    Version = 1
                };

                _db.SupplierInvoiceXmlFiles.Add(xmlFile);

                // 4. Update the invoice to reference the xml file
                var invoice = await _db.SupplierInvoices
                    .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == invoiceId, cancellationToken);
                if (invoice != null)
                {
                    invoice.OriginalXmlFileId = xmlFile.Id;
                }

                // 5. Complete job successfully
                job.Status = "COMPLETED";
                job.CompletedAt = DateTimeOffset.UtcNow;
                job.FinalStorageKey = finalKey;
                job.StorageStatus = "PROMOTED";
                job.CleanupRequired = true; // Queue temporary key for deletion/cleanup

                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                // Fallback state if promotion fails after database commit
                job.Status = "PROMOTION_PENDING";
                job.LastStorageError = ex.Message;
                await _db.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
