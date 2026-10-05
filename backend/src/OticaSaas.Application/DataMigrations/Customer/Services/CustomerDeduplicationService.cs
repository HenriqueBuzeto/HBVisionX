using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Customer.Abstractions;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Customer.Services;

public sealed class CustomerDeduplicationService : ICustomerDeduplicationService
{
    private readonly IEncryptionService _encryptionService;

    public CustomerDeduplicationService(IEncryptionService encryptionService)
    {
        _encryptionService = encryptionService;
    }

    public async Task<DeduplicationResult> EvaluateAsync(
        OticaSaas.Domain.Entities.Customer customer, 
        string sourcePrimaryKey,
        Guid tenantId, 
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        // 1. Check legacy key mapping in MigrationImportedEntities
        var existingImport = await dbContext.MigrationImportedEntities
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && 
                                      x.SourceTableName == "clientes" && 
                                      x.SourcePrimaryKey == sourcePrimaryKey &&
                                      x.EntityType == "Customer", cancellationToken);
        
        if (existingImport != null)
        {
            return new DeduplicationResult(
                DeduplicationDecision.Skip,
                "Registro já importado anteriormente via mapeamento de chave legada.",
                existingImport.EntityId
            );
        }

        // 2. Check CPF/CNPJ hash to prevent unique constraint failures, nullifying on duplicate
        if (!string.IsNullOrWhiteSpace(customer.Cpf))
        {
            var cleanDoc = System.Text.RegularExpressions.Regex.Replace(customer.Cpf, @"\D", "");
            var docHash = _encryptionService.HashNormalized(cleanDoc);

            var existingByCpf = await dbContext.Customers
                .AsNoTracking()
                .AnyAsync(x => x.TenantId == tenantId && 
                               x.CpfHash == docHash && 
                               x.DeletedAt == null, cancellationToken);
            if (existingByCpf)
            {
                customer.Cpf = null;
            }
        }

        return new DeduplicationResult(
            DeduplicationDecision.Insert,
            "Forced insert for complete migration."
        );
    }


}
