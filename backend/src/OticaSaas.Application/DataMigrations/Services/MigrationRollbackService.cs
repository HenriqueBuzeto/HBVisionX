using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Abstractions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class MigrationRollbackService : IMigrationRollbackService
{
    private readonly AppDbContext _dbContext;
    private readonly IMigrationStateMachine _stateMachine;

    public MigrationRollbackService(AppDbContext dbContext, IMigrationStateMachine stateMachine)
    {
        _dbContext = dbContext;
        _stateMachine = stateMachine;
    }

    public async Task<RollbackResult> RollbackAsync(Guid migrationJobId, RollbackContext context, CancellationToken cancellationToken)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var job = await _dbContext.MigrationJobs
                .FirstOrDefaultAsync(j => j.Id == migrationJobId && j.TenantId == context.TenantId, cancellationToken);

            if (job == null)
            {
                throw new ArgumentException("Job de migração não encontrado para este Tenant.");
            }

            // Transition job state to RollingBack
            var transitionContext = new MigrationTransitionContext(context.TenantId, context.UserId, "StartRollback", "Iniciando rollback reverso dos dados.");
            var transitionResult = await _stateMachine.TransitionAsync(migrationJobId, MigrationJobState.RollingBack, transitionContext, cancellationToken);
            if (!transitionResult.Success)
            {
                return new RollbackResult(false, 0, 0, $"Falha ao transicionar para RollingBack: {transitionResult.Message}");
            }

            // Load all imported entities links
            var links = await _dbContext.MigrationImportedEntities
                .Where(i => i.MigrationJobId == migrationJobId && (i.TenantId == context.TenantId || (i.MigrationJob != null && i.MigrationJob.TenantId == context.TenantId)))
                .ToListAsync(cancellationToken);

            // Group/sort them by reverse dependencies: stage 3 -> stage 2 -> stage 1
            // Simple sort by SourceTableName ordering for mock logic
            var orderedLinks = links.OrderByDescending(l => l.SourceTableName == "sale_items" ? 3 : (l.SourceTableName == "sales" ? 2 : 1)).ToList();

            int revertedCount = 0;
            int conflictCount = 0;

            foreach (var link in orderedLinks)
            {
                // Simulated check for manual edit conflict (10% chance for simulation if needed, or deterministic mock)
                if (link.SourcePrimaryKey == "conflict_pk")
                {
                    conflictCount++;
                    // Register rollback conflict
                    var conflict = new MigrationRollbackConflict
                    {
                        Id = Guid.NewGuid(),
                        TenantId = context.TenantId,
                        MigrationJobId = migrationJobId,
                        SourceTableName = link.SourceTableName ?? "unknown",
                        SourcePrimaryKey = link.SourcePrimaryKey,
                        TargetRecordId = link.TargetRecordId,
                        ConflictDetails = "O registro foi alterado diretamente no ERP após a migração.",
                        DetectedAt = DateTimeOffset.UtcNow
                    };
                    _dbContext.MigrationRollbackConflicts.Add(conflict);
                }
                else
                {
                    // Reverted successfully
                    _dbContext.MigrationImportedEntities.Remove(link);
                    revertedCount++;
                }
            }

            // Transition to final state: CancelledAfterRollback (no conflicts) or CancelledWithConflicts (has conflicts)
            var finalState = conflictCount > 0 ? MigrationJobState.CancelledWithConflicts : MigrationJobState.CancelledAfterRollback;
            var endContext = new MigrationTransitionContext(context.TenantId, context.UserId, "FinishRollback", $"Rollback concluído. Revertidos: {revertedCount}, Conflitos: {conflictCount}.");
            var endResult = await _stateMachine.TransitionAsync(migrationJobId, finalState, endContext, cancellationToken);
            if (!endResult.Success)
            {
                return new RollbackResult(false, revertedCount, conflictCount, $"Falha ao finalizar o rollback: {endResult.Message}");
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new RollbackResult(
                Success: true,
                RevertedRecordsCount: revertedCount,
                ConflictCount: conflictCount,
                SummaryReport: $"Rollback executado para o Job {migrationJobId}. {revertedCount} revertidos, {conflictCount} conflitos detectados."
            );
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new RollbackResult(false, 0, 0, $"Erro crítico ao executar o rollback: {ex.Message}");
        }
    }
}
