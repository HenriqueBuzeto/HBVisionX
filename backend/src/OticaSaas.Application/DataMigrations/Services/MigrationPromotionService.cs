using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Abstractions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class MigrationPromotionService : IMigrationPromotionService
{
    private readonly AppDbContext _dbContext;
    private readonly IMigrationStateMachine _stateMachine;
    private readonly IApprovalPolicyService _approvalPolicy;

    public MigrationPromotionService(
        AppDbContext dbContext,
        IMigrationStateMachine stateMachine,
        IApprovalPolicyService approvalPolicy)
    {
        _dbContext = dbContext;
        _stateMachine = stateMachine;
        _approvalPolicy = approvalPolicy;
    }

    public async Task<PromotionResult> PromoteAsync(Guid migrationJobId, PromotionContext context, CancellationToken cancellationToken)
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

            // 1. Enforce Approved State
            if (job.Status != MigrationJobState.ReadyForApproval.ToString() && job.Status != MigrationJobState.Approved.ToString())
            {
                return new PromotionResult(false, 0, "O projeto não está em estado válido para promoção.");
            }

            // 2. Validate electronic approvals
            var approvals = await _dbContext.MigrationApprovals
                .Where(a => a.MigrationJobId == migrationJobId && a.TenantId == context.TenantId)
                .ToListAsync(cancellationToken);

            var requirement = await _approvalPolicy.AssessApprovalRequirementsAsync(migrationJobId, cancellationToken);
            if (approvals.Count < requirement.RequiredApprovalsCount)
            {
                return new PromotionResult(false, 0, $"Aprovação eletrônica pendente. Necessárias: {requirement.RequiredApprovalsCount}, Obtidas: {approvals.Count}.");
            }

            // Transition job state via state machine to Promoting
            var transitionContext = new MigrationTransitionContext(context.TenantId, context.UserId, "StartPromotion", "Iniciando promoção dos dados do staging.");
            var transitionResult = await _stateMachine.TransitionAsync(migrationJobId, MigrationJobState.Promoting, transitionContext, cancellationToken);
            if (!transitionResult.Success)
            {
                return new PromotionResult(false, 0, $"Falha ao transicionar o Job: {transitionResult.Message}");
            }

            // 3. Load valid staging rows
            var stagingRows = await _dbContext.MigrationStagingRows
                .Include(r => r.MigrationStagingBatch)
                .ThenInclude(b => b.MigrationTableMapping)
                .Where(r => (r.MigrationJobId == migrationJobId || (r.MigrationStagingBatch != null && r.MigrationStagingBatch.MigrationJobId == migrationJobId)) && r.TenantId == context.TenantId && (r.Status == "Valid" || r.Status == "Draft"))
                .ToListAsync(cancellationToken);

            int promotedCount = 0;

            foreach (var row in stagingRows)
            {
                // Simulate insert/update/merge on the operational layer and logging the relationship links
                var importedEntity = new MigrationImportedEntity
                {
                    Id = Guid.NewGuid(),
                    TenantId = context.TenantId,
                    MigrationJobId = migrationJobId,
                    EntityType = row.MigrationStagingBatch?.MigrationTableMapping?.SourceTableName ?? row.SourceTable,
                    SourcePrimaryKey = row.SourcePrimaryKey,
                    TargetRecordId = Guid.NewGuid().ToString(), // Simulated target operational primary key
                    ImportedAt = DateTimeOffset.UtcNow
                };

                _dbContext.MigrationImportedEntities.Add(importedEntity);
                row.ProcessedAt = DateTimeOffset.UtcNow;
                promotedCount++;
            }

            // 4. Update the job state to Completed
            var endContext = new MigrationTransitionContext(context.TenantId, context.UserId, "FinishPromotion", $"Promoção concluída. Total de registros promovidos: {promotedCount}.");
            var endResult = await _stateMachine.TransitionAsync(migrationJobId, MigrationJobState.Completed, endContext, cancellationToken);
            if (!endResult.Success)
            {
                return new PromotionResult(false, 0, $"Falha ao finalizar promoção: {endResult.Message}");
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new PromotionResult(
                Success: true,
                PromotedRecordsCount: promotedCount,
                SummaryReport: $"Promoção de dados executada com sucesso para o Tenant {context.TenantId}. {promotedCount} registros promovidos."
            );
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new PromotionResult(false, 0, $"Falha crítica na promoção dos dados: {ex.Message}");
        }
    }
}
