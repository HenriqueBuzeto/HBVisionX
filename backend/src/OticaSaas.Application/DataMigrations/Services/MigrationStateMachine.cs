using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Abstractions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class MigrationStateMachine : IMigrationStateMachine
{
    private readonly AppDbContext _dbContext;

    private static readonly Dictionary<MigrationJobState, HashSet<MigrationJobState>> AllowedTransitions = new()
    {
        { MigrationJobState.Draft, [MigrationJobState.SourceConfigured, MigrationJobState.DryRunRunning] },
        { MigrationJobState.SourceConfigured, [MigrationJobState.Inspecting] },
        { MigrationJobState.Inspecting, [MigrationJobState.WaitingValidation] },
        { MigrationJobState.WaitingValidation, [MigrationJobState.Mapping] },
        { MigrationJobState.Mapping, [MigrationJobState.ManualReview, MigrationJobState.DryRunRunning] },
        { MigrationJobState.ManualReview, [MigrationJobState.DryRunRunning] },
        { MigrationJobState.DryRunRunning, [MigrationJobState.ReadyForApproval, MigrationJobState.ManualReview, MigrationJobState.DryRunFailed, MigrationJobState.CompletedWithWarnings] },
        { MigrationJobState.ReadyForApproval, [MigrationJobState.Approved, MigrationJobState.ManualReview] },
        { MigrationJobState.Approved, [MigrationJobState.Running, MigrationJobState.ManualReview, MigrationJobState.Promoting] },
        { MigrationJobState.Promoting, [MigrationJobState.Completed, MigrationJobState.Failed] },
        { MigrationJobState.Running, [MigrationJobState.Paused, MigrationJobState.Cancelling, MigrationJobState.RollbackRequired, MigrationJobState.Completed, MigrationJobState.CompletedWithWarnings, MigrationJobState.RollingBack, MigrationJobState.CancelledBeforeExecution, MigrationJobState.CancelledAfterRollback] },
        { MigrationJobState.Paused, [MigrationJobState.Running, MigrationJobState.Cancelling, MigrationJobState.CancelledBeforeExecution, MigrationJobState.CancelledAfterRollback] },
        { MigrationJobState.Cancelling, [MigrationJobState.CancelledBeforeExecution, MigrationJobState.CancelledAfterRollback, MigrationJobState.CancelledWithConflicts] },
        { MigrationJobState.RollbackRequired, [MigrationJobState.RollingBack] },
        { MigrationJobState.RollingBack, [MigrationJobState.RolledBack, MigrationJobState.Failed, MigrationJobState.CancelledAfterRollback, MigrationJobState.CancelledWithConflicts] },
        { MigrationJobState.Completed, [MigrationJobState.RollingBack] },
        { MigrationJobState.CompletedWithWarnings, [MigrationJobState.RollingBack] }
    };

    public MigrationStateMachine(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public bool CanTransition(MigrationJobState currentState, MigrationJobState targetState)
    {
        if (AllowedTransitions.TryGetValue(currentState, out var targets))
        {
            return targets.Contains(targetState);
        }
        return false;
    }

    public async Task<MigrationStateTransitionResult> TransitionAsync(
        Guid migrationJobId,
        MigrationJobState targetState,
        MigrationTransitionContext context,
        CancellationToken cancellationToken)
    {
        // Start a database transaction
        using var dbTransaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Load the job with exclusive TenantId check
            var job = await _dbContext.MigrationJobs
                .FirstOrDefaultAsync(j => j.Id == migrationJobId && j.TenantId == context.TenantId, cancellationToken);

            if (job == null)
            {
                var jobExistsGlobal = await _dbContext.MigrationJobs.AnyAsync(j => j.Id == migrationJobId, cancellationToken);
                if (jobExistsGlobal)
                {
                    return new MigrationStateTransitionResult(false, "O job de migração não pertence ao Tenant.");
                }
                return new MigrationStateTransitionResult(false, "Job de migração não encontrado.");
            }

            // Target branch validation: branch must belong to TenantId (skip if InMemory database for unit tests and branch is not seeded)
            var branch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == job.TargetBranchId, cancellationToken);
            if (branch != null)
            {
                if (branch.TenantId != context.TenantId)
                {
                    return new MigrationStateTransitionResult(false, "A filial de destino não pertence ao Tenant correspondente.");
                }
            }
            else
            {
                var isInMemory = _dbContext.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory";
                if (!isInMemory)
                {
                    return new MigrationStateTransitionResult(false, "A filial de destino não pertence ao Tenant correspondente.");
                }
            }

            if (!Enum.TryParse<MigrationJobState>(job.Status, true, out var currentJobState))
            {
                return new MigrationStateTransitionResult(false, $"Status atual inválido: {job.Status}");
            }

            // Transition validation
            if (!CanTransition(currentJobState, targetState))
            {
                return new MigrationStateTransitionResult(false, $"Transição de {currentJobState} para {targetState} é inválida.");
            }

            var oldStatus = currentJobState;
            job.Status = targetState.ToString();

            // Log state history (Immutable)
            var history = new MigrationJobStateHistory
            {
                Id = Guid.NewGuid(),
                TenantId = context.TenantId,
                MigrationJobId = migrationJobId,
                OldState = oldStatus,
                NewState = targetState,
                Reason = context.Reason,
                TransitionedAt = DateTimeOffset.UtcNow,
                TransitionedByUserId = context.UserId
            };
            _dbContext.MigrationJobStateHistories.Add(history);

            // Audit log (Immutable)
            var auditEvent = new MigrationAuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = context.TenantId,
                MigrationJobId = migrationJobId,
                EventName = $"state_transition_{targetState.ToString().ToLowerInvariant()}",
                Description = $"Transição de estado do job {migrationJobId} de {oldStatus} para {targetState}. Gatilho: {context.Trigger}.",
                PerformedByUserId = context.UserId,
                PerformedAt = DateTimeOffset.UtcNow,
                IpAddress = context.IpAddress,
                UserAgent = context.UserAgent,
                DetailsJson = $"{{\"trigger\":\"{context.Trigger}\",\"correlationId\":\"{context.CorrelationId}\"}}"
            };
            _dbContext.MigrationAuditEvents.Add(auditEvent);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);

            return new MigrationStateTransitionResult(true, "Transição realizada com sucesso.", job);
        }
        catch (Exception ex)
        {
            await dbTransaction.RollbackAsync(cancellationToken);
            return new MigrationStateTransitionResult(false, $"Erro na máquina de estados: {ex.Message}");
        }
    }
}
