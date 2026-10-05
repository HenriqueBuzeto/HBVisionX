using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

using Microsoft.Extensions.Options;

namespace OticaSaas.Application.Services.Purchases
{
    public sealed class SupplierInvoiceImportService : ISupplierInvoiceImportService
    {
        private readonly AppDbContext _db;
        private readonly INfeStorageService _storageService;
        private readonly NfeImportOptions _options;

        public SupplierInvoiceImportService(
            AppDbContext db,
            INfeStorageService storageService,
            IOptions<NfeImportOptions> options)
        {
            _db = db;
            _storageService = storageService;
            _options = options.Value;
        }

        public async Task<Guid> SubmitImportJobAsync(
            Guid tenantId,
            Guid branchId,
            Guid userId,
            string fileName,
            long contentLength,
            Stream fileStream,
            string idempotencyKey,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new ArgumentException("File name must be specified.");
            }

            // 1. Stream, limit check, and compute SHA-256 incrementally
            using var sha256 = SHA256.Create();
            byte[] buffer = new byte[8192];
            long totalRead = 0;
            using var memoryStream = new MemoryStream();
            int read;

            while ((read = await fileStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
            {
                totalRead += read;
                if (totalRead > _options.MaxFileSizeBytes)
                {
                    throw new ArgumentException($"XML file size exceeds the {_options.MaxFileSizeBytes} bytes limit.");
                }
                sha256.TransformBlock(buffer, 0, read, null, 0);
                memoryStream.Write(buffer, 0, read);
            }
            sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            
            if (sha256.Hash == null)
            {
                throw new InvalidOperationException("Could not calculate file hash.");
            }

            string hash = BitConverter.ToString(sha256.Hash).Replace("-", "").ToLowerInvariant();
            byte[] fileContent = memoryStream.ToArray();

            // 2. Validate Request Idempotency Key
            var existingJob = await _db.SupplierInvoiceImportJobs
                .FirstOrDefaultAsync(j => j.TenantId == tenantId && j.IdempotencyKey == idempotencyKey, cancellationToken);
            if (existingJob != null)
            {
                if (existingJob.XmlHash == hash)
                {
                    return existingJob.Id;
                }
                else
                {
                    throw new InvalidOperationException("Idempotency conflict. Key already used with a different payload.");
                }
            }

            // 3. Check duplicate file hash in completed invoices/jobs (File Hash duplicade protection)
            var duplicateHashJob = await _db.SupplierInvoiceImportJobs
                .FirstOrDefaultAsync(j => j.TenantId == tenantId && j.XmlHash == hash && j.Status == "COMPLETED", cancellationToken);
            if (duplicateHashJob != null)
            {
                return duplicateHashJob.Id;
            }

            // 4. Store temporary file
            string tempStorageKey = await _storageService.StoreTemporaryAsync(tenantId, fileContent, Path.GetFileName(fileName), cancellationToken);

            // 5. Create queued import job
            var job = new SupplierInvoiceImportJob
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                Status = "QUEUED",
                OriginalFileName = Path.GetFileName(fileName),
                ContentLength = fileContent.Length,
                XmlHash = hash,
                StartedAt = DateTimeOffset.UtcNow,
                AttemptCount = 0,
                MaxAttempts = 5,
                IdempotencyKey = idempotencyKey,
                CorrelationId = Guid.NewGuid(),
                TemporaryStorageKey = tempStorageKey,
                StorageStatus = "TEMPORARY_STORED"
            };

            _db.SupplierInvoiceImportJobs.Add(job);
            await _db.SaveChangesAsync(cancellationToken);

            return job.Id;
        }
    }
}
