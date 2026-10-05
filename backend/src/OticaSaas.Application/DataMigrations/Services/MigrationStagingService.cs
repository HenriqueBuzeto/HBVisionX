using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Abstractions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class MigrationStagingService : IMigrationStagingService
{
    private readonly AppDbContext _dbContext;

    public MigrationStagingService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task CleanOldStagingDataAsync(Guid jobId, Guid tenantId, CancellationToken cancellationToken)
    {
        var job = await _dbContext.MigrationJobs
            .FirstOrDefaultAsync(j => j.Id == jobId && j.TenantId == tenantId, cancellationToken);

        if (job == null)
        {
            throw new ArgumentException("Job de migração não encontrado para este Tenant.");
        }

        // Only allow cleanup if in terminal status and not pending rollback/investigation
        bool isTerminal = job.Status == MigrationJobState.Completed.ToString() ||
                           job.Status == MigrationJobState.CompletedWithWarnings.ToString() ||
                           job.Status == MigrationJobState.RolledBack.ToString() ||
                           job.Status == MigrationJobState.CancelledBeforeExecution.ToString() ||
                           job.Status == MigrationJobState.CancelledAfterRollback.ToString();

        if (!isTerminal)
        {
            throw new InvalidOperationException("Não é possível limpar dados de staging de um job ativo ou em estado de erro pendente.");
        }

        // Start transaction
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Remove Staging Rows
            var rows = await _dbContext.MigrationStagingRows
                .Where(r => r.MigrationStagingBatch!.MigrationJobId == jobId && r.MigrationStagingBatch.MigrationJob!.TenantId == tenantId)
                .ToListAsync(cancellationToken);

            if (rows.Count > 0)
            {
                _dbContext.MigrationStagingRows.RemoveRange(rows);
            }

            // Remove Staging Batches
            var batches = await _dbContext.MigrationStagingBatches
                .Where(b => b.MigrationJobId == jobId && b.MigrationJob!.TenantId == tenantId)
                .ToListAsync(cancellationToken);

            if (batches.Count > 0)
            {
                _dbContext.MigrationStagingBatches.RemoveRange(batches);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
