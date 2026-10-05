using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record MigrationTransitionContext(
    Guid TenantId,
    Guid UserId,
    string Trigger,
    string? Reason = null,
    Guid? CorrelationId = null,
    string? IpAddress = null,
    string? UserAgent = null);

public record MigrationStateTransitionResult(
    bool Success,
    string? Message = null,
    MigrationJob? Job = null);

public interface IMigrationStateMachine
{
    bool CanTransition(
        MigrationJobState currentState,
        MigrationJobState targetState);

    Task<MigrationStateTransitionResult> TransitionAsync(
        Guid migrationJobId,
        MigrationJobState targetState,
        MigrationTransitionContext context,
        CancellationToken cancellationToken);
}
