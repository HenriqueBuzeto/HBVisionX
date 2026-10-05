using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases
{
    public sealed class SupplierInvoiceImportProcessor : ISupplierInvoiceImportProcessor
    {
        private readonly AppDbContext _db;
        private readonly INfeStorageService _storageService;
        private readonly INfeParserService _parserService;
        private readonly ISupplierInvoiceDuplicateService _duplicateService;
        private readonly ISupplierResolutionService _supplierResolutionService;
        private readonly ISupplierInvoicePersistenceService _persistenceService;
        private readonly ISupplierInvoiceStorageCoordinator _storageCoordinator;

        public SupplierInvoiceImportProcessor(
            AppDbContext db,
            INfeStorageService storageService,
            INfeParserService parserService,
            ISupplierInvoiceDuplicateService duplicateService,
            ISupplierResolutionService supplierResolutionService,
            ISupplierInvoicePersistenceService persistenceService,
            ISupplierInvoiceStorageCoordinator storageCoordinator)
        {
            _db = db;
            _storageService = storageService;
            _parserService = parserService;
            _duplicateService = duplicateService;
            _supplierResolutionService = supplierResolutionService;
            _persistenceService = persistenceService;
            _storageCoordinator = storageCoordinator;
        }

        public async Task ProcessJobAsync(Guid tenantId, Guid jobId, Guid userId, CancellationToken cancellationToken)
        {
            var job = await _db.SupplierInvoiceImportJobs
                .FirstOrDefaultAsync(j => j.TenantId == tenantId && j.Id == jobId, cancellationToken);

            if (job == null)
            {
                throw new ArgumentException($"Import job with ID {jobId} not found.");
            }

            // 1. Download XML content from temporary storage
            byte[] xmlBytes;
            try
            {
                if (string.IsNullOrEmpty(job.TemporaryStorageKey))
                {
                    throw new InvalidOperationException("No temporary storage key defined on job.");
                }
                xmlBytes = await _storageService.DownloadAsync(tenantId, job.TemporaryStorageKey, cancellationToken);
            }
            catch (Exception ex)
            {
                job.FailureCode = "STORAGE_TEMPORARY_FAILURE";
                job.FailureMessage = $"Failed to download XML from temporary storage: {ex.Message}";
                throw; // Retryable
            }

            // 2. Parse XML safely
            string xmlContent;
            ParsedNfe parsedNfe;
            try
            {
                xmlContent = Encoding.UTF8.GetString(xmlBytes);
                parsedNfe = _parserService.Parse(xmlContent);
            }
            catch (ArgumentException ex)
            {
                // Schema/DTD/XXE validation or malformed XML is a fatal error
                job.Status = "FAILED";
                job.FailedAt = DateTimeOffset.UtcNow;
                job.FailureCode = "XML_SCHEMA_INVALID";
                job.FailureMessage = ex.Message;
                await _db.SaveChangesAsync(cancellationToken);
                return;
            }
            catch (Exception ex)
            {
                job.Status = "FAILED";
                job.FailedAt = DateTimeOffset.UtcNow;
                job.FailureCode = "XML_PARSING_FATAL";
                job.FailureMessage = ex.Message;
                await _db.SaveChangesAsync(cancellationToken);
                return;
            }

            // Validate signature status
            if (parsedNfe.SignatureStatus == "INVALID")
            {
                job.Status = "FAILED";
                job.FailedAt = DateTimeOffset.UtcNow;
                job.FailureCode = "XML_SIGNATURE_INVALID";
                job.FailureMessage = "A assinatura criptográfica do documento XML é inválida.";
                await _db.SaveChangesAsync(cancellationToken);
                return;
            }

            // Validate SEFAZ protocol status
            if (parsedNfe.AuthorizationStatus == "INVALID")
            {
                job.Status = "FAILED";
                job.FailedAt = DateTimeOffset.UtcNow;
                job.FailureCode = "NFE_NOT_AUTHORIZED";
                job.FailureMessage = "O protocolo de autorização da NF-e é inválido ou divergente.";
                await _db.SaveChangesAsync(cancellationToken);
                return;
            }

            // 3. Duplicate checks
            var dupResult = await _duplicateService.CheckDuplicatesAsync(tenantId, parsedNfe.AccessKey, job.XmlHash, cancellationToken);
            if (dupResult.Status == DuplicateCheckStatus.ConflictDifferentHash)
            {
                job.Status = "FAILED";
                job.FailedAt = DateTimeOffset.UtcNow;
                job.FailureCode = "DUPLICATE_ACCESS_KEY_CONFLICT";
                job.FailureMessage = dupResult.Message;
                await _db.SaveChangesAsync(cancellationToken);
                return;
            }
            else if (dupResult.Status == DuplicateCheckStatus.InconsistentAccessKey)
            {
                job.Status = "FAILED";
                job.FailedAt = DateTimeOffset.UtcNow;
                job.FailureCode = "XML_INCONSISTENCY";
                job.FailureMessage = dupResult.Message;
                await _db.SaveChangesAsync(cancellationToken);
                return;
            }
            else if (dupResult.Status == DuplicateCheckStatus.AlreadyImported)
            {
                // Return success immediately if already processed
                job.Status = "COMPLETED";
                job.CompletedAt = DateTimeOffset.UtcNow;
                job.SupplierInvoiceId = dupResult.ExistingInvoiceId;
                await _db.SaveChangesAsync(cancellationToken);
                return;
            }

            // 4. Resolve Issuer/Supplier
            SupplierResolutionResult supplierResolution;
            try
            {
                supplierResolution = await _supplierResolutionService.ResolveSupplierAsync(
                    tenantId,
                    job.BranchId,
                    parsedNfe.IssuerCnpj,
                    parsedNfe.IssuerName,
                    parsedNfe.IssuerStateRegistration,
                    parsedNfe.IssuerAddress,
                    userId,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                job.FailureCode = "DATABASE_RETRYABLE_FAILURE";
                job.FailureMessage = $"Failed to resolve supplier candidate: {ex.Message}";
                throw; // Retryable
            }

            // 5. Persist Invoice
            SupplierInvoice invoice;
            try
            {
                invoice = await _persistenceService.PersistInvoiceAsync(
                    tenantId,
                    job.BranchId,
                    parsedNfe,
                    job.XmlHash,
                    null, // originalXmlFileId will be linked during promotion
                    supplierResolution,
                    userId,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                job.FailureCode = "DATABASE_RETRYABLE_FAILURE";
                job.FailureMessage = $"Failed to save invoice database records: {ex.Message}";
                throw; // Retryable
            }

            // Link invoice to job
            job.SupplierInvoiceId = invoice.Id;
            await _db.SaveChangesAsync(cancellationToken);

            // 6. Promote files from temporary folder to definitive storage
            await _storageCoordinator.PromoteStorageAsync(tenantId, job.Id, invoice.Id, userId, cancellationToken);
        }
    }
}
