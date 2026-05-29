namespace OticaSaas.Domain.Entities;

public sealed class CrmAutomation
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid WorkflowId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? TriggerSaleId { get; set; }
    public string Status { get; set; } = "pending"; // pending, running, completed, failed, cancelled
    public int CurrentStepIndex { get; set; } = 0;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? FailedAt { get; set; }
    public string? FailureReason { get; set; }
    public int RetryCount { get; set; } = 0;
    public DateTimeOffset? NextRetryAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    // Navigation properties
    public CrmWorkflow Workflow { get; set; } = null!;
    public ICollection<CrmAutomationExecution> Executions { get; set; } = new List<CrmAutomationExecution>();
}
