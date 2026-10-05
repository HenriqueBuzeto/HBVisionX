using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases
{
    public enum DuplicateCheckStatus
    {
        Ok,
        AlreadyImported,
        ConflictDifferentHash,
        InconsistentAccessKey
    }

    public sealed class DuplicateCheckResult
    {
        public DuplicateCheckStatus Status { get; }
        public Guid? ExistingInvoiceId { get; }
        public string Message { get; }

        public DuplicateCheckResult(DuplicateCheckStatus status, Guid? existingInvoiceId = null, string message = "")
        {
            Status = status;
            ExistingInvoiceId = existingInvoiceId;
            Message = message;
        }
    }

    public interface ISupplierInvoiceDuplicateService
    {
        Task<DuplicateCheckResult> CheckDuplicatesAsync(
            Guid tenantId,
            string accessKey,
            string xmlHash,
            CancellationToken cancellationToken);
    }
}
