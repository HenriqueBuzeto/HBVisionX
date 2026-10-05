namespace OticaSaas.Domain.Entities;

public enum MigrationJobState
{
    Draft,
    SourceConfigured,
    Inspecting,
    WaitingValidation,
    Mapping,
    ManualReview,
    DryRunRunning,
    DryRunCompletedWithIssues,
    DryRunFailed,
    ReadyForApproval,
    Approved,
    Running,
    Paused,
    CompletedWithWarnings,
    Completed,
    Failed,
    RollbackRequired,
    RollingBack,
    RolledBack,
    CancelledBeforeExecution,
    CancelledAfterRollback,
    CancelledWithConflicts,
    Promoting,
    Cancelling
}

public enum MigrationOperationType
{
    Insert,
    Update,
    Merge,
    Skip,
    Quarantine
}

public enum MigrationValidationStatus
{
    Valid,
    Warning,
    Error
}
