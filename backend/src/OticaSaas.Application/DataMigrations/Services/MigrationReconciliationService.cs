using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Abstractions;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class MigrationReconciliationService : IMigrationReconciliationService
{
    private readonly AppDbContext _dbContext;

    public MigrationReconciliationService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ReconciliationResult> ReconcileEntityAsync(Guid jobId, Guid tenantId, string entityName, CancellationToken cancellationToken)
    {
        int stagedCount = await _dbContext.MigrationStagingRows
            .CountAsync(r => (r.MigrationJobId == jobId || (r.MigrationStagingBatch != null && r.MigrationStagingBatch.MigrationJobId == jobId)) && r.TenantId == tenantId && (r.SourceTable == entityName || (r.MigrationStagingBatch != null && r.MigrationStagingBatch.MigrationTableMapping != null && r.MigrationStagingBatch.MigrationTableMapping.SourceTableName == entityName)), cancellationToken);

        int validCount = await _dbContext.MigrationStagingRows
            .CountAsync(r => (r.MigrationJobId == jobId || (r.MigrationStagingBatch != null && r.MigrationStagingBatch.MigrationJobId == jobId)) && r.TenantId == tenantId && (r.SourceTable == entityName || (r.MigrationStagingBatch != null && r.MigrationStagingBatch.MigrationTableMapping != null && r.MigrationStagingBatch.MigrationTableMapping.SourceTableName == entityName)) && (r.Status == "Valid" || r.Status == "Draft"), cancellationToken);

        int quarantinedCount = await _dbContext.MigrationQuarantineRecords
            .CountAsync(q => q.MigrationJobId == jobId && q.TenantId == tenantId && q.SourceTableName == entityName, cancellationToken);

        int promotedCount = await _dbContext.MigrationImportedEntities
            .CountAsync(i => i.MigrationJobId == jobId && (i.TenantId == tenantId || (i.MigrationJob != null && i.MigrationJob.TenantId == tenantId)) && i.EntityType == entityName, cancellationToken);

        // Define a simple balanced equation
        int sourceCount = stagedCount;
        int remainingDiff = sourceCount - (promotedCount + quarantinedCount);
        bool isBalanced = remainingDiff == 0;

        var metrics = new ReconciliationMetrics(
            SourceCount: sourceCount,
            StagedCount: stagedCount,
            ValidCount: validCount,
            InsertedCount: promotedCount,
            UpdatedCount: 0,
            MergedCount: 0,
            IgnoredCount: 0,
            QuarantinedCount: quarantinedCount,
            FailedDataCount: 0,
            TechnicalFailureCount: 0
        );

        string report = $"Reconciliação da entidade {entityName}: Lidos: {sourceCount}, Promovidos: {promotedCount}, Quarentenados: {quarantinedCount}, Divergência: {remainingDiff}.";

        return new ReconciliationResult(isBalanced, report, metrics);
    }

    public async Task<ReconciliationResult> ReconcileJobAsync(Guid jobId, Guid tenantId, CancellationToken cancellationToken)
    {
        int stagedCount = await _dbContext.MigrationStagingRows
            .CountAsync(r => (r.MigrationJobId == jobId || (r.MigrationStagingBatch != null && r.MigrationStagingBatch.MigrationJobId == jobId)) && r.TenantId == tenantId, cancellationToken);

        int validCount = await _dbContext.MigrationStagingRows
            .CountAsync(r => r.MigrationStagingBatch!.MigrationJobId == jobId && r.MigrationStagingBatch.MigrationJob!.TenantId == tenantId && r.Status == "Valid", cancellationToken);

        int quarantinedCount = await _dbContext.MigrationQuarantineRecords
            .CountAsync(q => q.MigrationJobId == jobId && q.TenantId == tenantId, cancellationToken);

        int promotedCount = await _dbContext.MigrationImportedEntities
            .CountAsync(i => i.MigrationJobId == jobId && i.MigrationJob!.TenantId == tenantId, cancellationToken);

        int sourceCount = stagedCount;
        int remainingDiff = sourceCount - (promotedCount + quarantinedCount);
        bool isBalanced = remainingDiff == 0;

        var metrics = new ReconciliationMetrics(
            SourceCount: sourceCount,
            StagedCount: stagedCount,
            ValidCount: validCount,
            InsertedCount: promotedCount,
            UpdatedCount: 0,
            MergedCount: 0,
            IgnoredCount: 0,
            QuarantinedCount: quarantinedCount,
            FailedDataCount: 0,
            TechnicalFailureCount: 0
        );

        string report = $"Reconciliação Geral do Job: Lidos: {sourceCount}, Promovidos: {promotedCount}, Quarentenados: {quarantinedCount}, Divergência: {remainingDiff}.";

        return new ReconciliationResult(isBalanced, report, metrics);
    }
}
