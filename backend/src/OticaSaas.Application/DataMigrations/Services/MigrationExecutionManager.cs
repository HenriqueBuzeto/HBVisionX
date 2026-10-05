using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Abstractions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class MigrationExecutionManager : IMigrationExecutionManager
{
    private readonly AppDbContext _dbContext;
    private readonly IMigrationStateMachine _stateMachine;

    public MigrationExecutionManager(AppDbContext dbContext, IMigrationStateMachine stateMachine)
    {
        _dbContext = dbContext;
        _stateMachine = stateMachine;
    }

    public async Task<ExecutionControlResult> RequestPauseAsync(Guid jobId, Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        var job = await _dbContext.MigrationJobs
            .FirstOrDefaultAsync(j => j.Id == jobId && j.TenantId == tenantId, cancellationToken);

        if (job == null)
        {
            return new ExecutionControlResult(false, "Job de migração não encontrado.");
        }

        if (job.Status != MigrationJobState.Running.ToString())
        {
            return new ExecutionControlResult(false, "Somente jobs em execução podem ser pausados.");
        }

        var context = new MigrationTransitionContext(tenantId, userId, "Pause", "Pausa solicitada pelo usuário.");
        var transitionResult = await _stateMachine.TransitionAsync(jobId, MigrationJobState.Paused, context, cancellationToken);

        return new ExecutionControlResult(transitionResult.Success, transitionResult.Message ?? string.Empty);
    }

    public async Task<ExecutionControlResult> ResumeAsync(Guid jobId, Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        var job = await _dbContext.MigrationJobs
            .FirstOrDefaultAsync(j => j.Id == jobId && j.TenantId == tenantId, cancellationToken);

        if (job == null)
        {
            return new ExecutionControlResult(false, "Job de migração não encontrado.");
        }

        if (job.Status != MigrationJobState.Paused.ToString())
        {
            return new ExecutionControlResult(false, "Somente jobs pausados podem ser retomados.");
        }

        var context = new MigrationTransitionContext(tenantId, userId, "Resume", "Retomada solicitada pelo usuário.");
        var transitionResult = await _stateMachine.TransitionAsync(jobId, MigrationJobState.Running, context, cancellationToken);

        return new ExecutionControlResult(transitionResult.Success, transitionResult.Message ?? string.Empty);
    }

    public async Task<ExecutionControlResult> RequestCancelAsync(Guid jobId, Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        var job = await _dbContext.MigrationJobs
            .FirstOrDefaultAsync(j => j.Id == jobId && j.TenantId == tenantId, cancellationToken);

        if (job == null)
        {
            return new ExecutionControlResult(false, "Job de migração não encontrado.");
        }

        bool hasPromotedRecords = await _dbContext.MigrationImportedEntities
            .AnyAsync(i => i.MigrationJobId == jobId && i.MigrationJob!.TenantId == tenantId, cancellationToken);

        MigrationJobState targetState = hasPromotedRecords 
            ? MigrationJobState.CancelledAfterRollback 
            : MigrationJobState.CancelledBeforeExecution;

        var context = new MigrationTransitionContext(tenantId, userId, "Cancel", "Cancelamento solicitado pelo usuário.");
        var transitionResult = await _stateMachine.TransitionAsync(jobId, targetState, context, cancellationToken);

        return new ExecutionControlResult(transitionResult.Success, transitionResult.Message ?? string.Empty);
    }
}
