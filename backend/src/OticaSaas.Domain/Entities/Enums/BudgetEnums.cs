namespace OticaSaas.Domain.Entities.Enums;

public enum BudgetStatus
{
    DRAFT = 1,
    SUBMITTED = 2,
    APPROVED = 3,
    ACTIVE = 4,
    SUPERSEDED = 5,
    CLOSED = 6,
    REJECTED = 7
}

public enum BudgetNature
{
    REVENUE = 1,
    EXPENSE = 2,
    CAPEX = 3,
    CASH_IN = 4,
    CASH_OUT = 5
}

public enum EvaluationBasis
{
    ACCRUED = 1,
    COMMITTED_PLUS_ACCRUED = 2,
    CASH = 3,
    FORECAST = 4
}

public enum AlertSeverity
{
    INFO = 1,
    WARNING = 2,
    CRITICAL = 3
}

public enum AlertDirection
{
    OVER_BUDGET,
    UNDER_TARGET
}

public class BudgetActiveRevisionAmbiguityException : Exception
{
    public Guid BudgetId { get; }
    public IReadOnlyList<Guid> ConflictingRevisionIds { get; }

    public BudgetActiveRevisionAmbiguityException(Guid budgetId, IEnumerable<Guid> conflictingRevisionIds)
        : base($"Data Anomaly: Budget '{budgetId}' has multiple ACTIVE revisions: [{string.Join(", ", conflictingRevisionIds)}]")
    {
        BudgetId = budgetId;
        ConflictingRevisionIds = conflictingRevisionIds.ToList();
    }
}
