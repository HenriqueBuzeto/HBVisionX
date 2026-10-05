using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Inventory;

public class StockMigrationGate
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<StockMigrationGate> _logger;

    public StockMigrationGate(AppDbContext dbContext, ILogger<StockMigrationGate> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task MigrateAsync(bool apply = false, CancellationToken cancellationToken = default)
    {
        var mode = apply ? "APPLY (Escrita)" : "DRY-RUN (Leitura)";
        _logger.LogInformation("==================================================");
        _logger.LogInformation("STOCK MIGRATION GATE - {Mode}", mode);
        _logger.LogInformation("Consolidando StockLocationBalance em StockBalance...");
        
        if (apply)
        {
            var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production";
            if (env == "Production")
            {
                _logger.LogWarning("⚠️  AMBIENTE DE PRODUÇÃO DETECTADO.");
                _logger.LogWarning("⚠️  CERTIFIQUE-SE DE TER UM BACKUP DO BANCO DE DADOS ANTES DE PROSSEGUIR.");
                _logger.LogWarning("⚠️  TABELAS AFETADAS: StockBalance, StockLocationBalance.");
                _logger.LogWarning("⚠️  ESTRATÉGIA DE ROLLBACK: Restore do backup da base de dados.");
            }
        }

        using var transaction = apply ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;

        try
        {
            var locations = await _dbContext.StockLocationBalances
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            int consolidatedCount = 0;
            int newBalances = 0;
            int updatedBalances = 0;

            var groups = locations.GroupBy(x => new 
            { 
                x.TenantId, 
                x.BranchId, 
                WarehouseId = x.WarehouseId,
                x.ProductId, 
                x.ProductVariantId 
            });

            foreach (var group in groups)
            {
                if (group.Key.WarehouseId == Guid.Empty)
                {
                    _logger.LogWarning("Pulando registro sem depósito (Orphan): Tenant={TenantId}, Branch={BranchId}, Product={ProductId}", 
                        group.Key.TenantId, group.Key.BranchId, group.Key.ProductId);
                    continue;
                }

                var balance = await _dbContext.StockBalances
                    .FirstOrDefaultAsync(b => 
                        b.TenantId == group.Key.TenantId &&
                        b.BranchId == group.Key.BranchId &&
                        b.WarehouseId == group.Key.WarehouseId &&
                        b.ProductId == group.Key.ProductId &&
                        b.ProductVariantId == group.Key.ProductVariantId, 
                        cancellationToken);

                if (balance == null)
                {
                    balance = new StockBalance
                    {
                        TenantId = group.Key.TenantId,
                        BranchId = group.Key.BranchId,
                        WarehouseId = group.Key.WarehouseId,
                        ProductId = group.Key.ProductId,
                        ProductVariantId = group.Key.ProductVariantId,
                        PhysicalQuantity = 0,
                        ReservedQuantity = 0,
                        BlockedQuantity = 0,
                        QuarantineQuantity = 0,
                        Status = "active"
                    };
                    if (apply) _dbContext.StockBalances.Add(balance);
                    newBalances++;
                }
                else
                {
                    updatedBalances++;
                }

                var sumPhysical = group.Sum(x => x.PhysicalQty);
                var sumBlocked = group.Sum(x => x.BlockedQty);

                if (apply)
                {
                    balance.PhysicalQuantity = sumPhysical;
                    balance.BlockedQuantity = sumBlocked; 
                    
                    // Nota sobre os buckets legados:
                    // Os campos LegacyInTransferQuantity, LegacyInConditionalQuantity, e LegacyConsignedQuantity
                    // já existem na tabela StockBalance, caso houvessem registros neles antes da migração, 
                    // eles não são sobrescritos aqui. Os registros em StockLocationBalance só impactavam Physical.
                }

                consolidatedCount++;
            }

            if (apply)
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
                
                // Validação Pós-Migração
                var postCheck = await _dbContext.StockBalances.AnyAsync(b => b.PhysicalQuantity < 0, cancellationToken);
                if (postCheck)
                {
                    _logger.LogCritical("CRITICAL CONFLICT DETECTED: PhysicalQuantity negativo encontrado pós-migração. ROLLBACK INICIADO.");
                    await transaction!.RollbackAsync(cancellationToken);
                    return;
                }

                await transaction!.CommitAsync(cancellationToken);
                _logger.LogInformation("✅ Migração COMMITADA com sucesso.");
            }

            _logger.LogInformation("==================================================");
            _logger.LogInformation("RELATÓRIO DO MIGRATION GATE:");
            _logger.LogInformation("Total de agrupamentos analisados: {ConsolidatedCount}", consolidatedCount);
            _logger.LogInformation("Novos StockBalances que seriam criados: {NewBalances}", newBalances);
            _logger.LogInformation("StockBalances existentes que seriam atualizados: {UpdatedBalances}", updatedBalances);
            _logger.LogInformation("==================================================");
        }
        catch (Exception ex)
        {
            if (apply && transaction != null)
            {
                _logger.LogError(ex, "Erro durante a migração. ROLLBACK INICIADO.");
                await transaction.RollbackAsync(cancellationToken);
            }
            throw;
        }
    }
}
