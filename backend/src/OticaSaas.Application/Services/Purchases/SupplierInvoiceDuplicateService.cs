using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases
{
    public sealed class SupplierInvoiceDuplicateService : ISupplierInvoiceDuplicateService
    {
        private readonly AppDbContext _db;

        public SupplierInvoiceDuplicateService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<DuplicateCheckResult> CheckDuplicatesAsync(
            Guid tenantId,
            string accessKey,
            string xmlHash,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(accessKey) || accessKey.Length != 44)
            {
                return new DuplicateCheckResult(DuplicateCheckStatus.InconsistentAccessKey, message: "Chave de acesso inválida ou com tamanho incorreto.");
            }

            // 1. Same Access Key check
            var invoiceByAccessKey = await _db.SupplierInvoices
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.AccessKey == accessKey, cancellationToken);

            if (invoiceByAccessKey != null)
            {
                if (invoiceByAccessKey.XmlHash == xmlHash)
                {
                    return new DuplicateCheckResult(
                        DuplicateCheckStatus.AlreadyImported, 
                        invoiceByAccessKey.Id, 
                        "Nota fiscal já importada anteriormente.");
                }
                else
                {
                    return new DuplicateCheckResult(
                        DuplicateCheckStatus.ConflictDifferentHash, 
                        invoiceByAccessKey.Id, 
                        "Conflito de duplicidade. A chave de acesso já existe com um payload XML diferente.");
                }
            }

            // 2. Same Hash check (different Access Key, since same AccessKey was checked above)
            var invoiceByHash = await _db.SupplierInvoices
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.XmlHash == xmlHash, cancellationToken);

            if (invoiceByHash != null)
            {
                return new DuplicateCheckResult(
                    DuplicateCheckStatus.InconsistentAccessKey, 
                    invoiceByHash.Id, 
                    $"Inconsistência de arquivo. O mesmo conteúdo XML foi importado sob a chave de acesso {invoiceByHash.AccessKey}.");
            }

            return new DuplicateCheckResult(DuplicateCheckStatus.Ok);
        }
    }
}
