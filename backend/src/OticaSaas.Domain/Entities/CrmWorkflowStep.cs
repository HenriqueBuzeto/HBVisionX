namespace OticaSaas.Domain.Entities;

public sealed class CrmWorkflowStep
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid WorkflowId { get; set; }
    public string Type { get; set; } = string.Empty; // delay, message, condition, action, branch
    public string Name { get; set; } = string.Empty;
    public int Order { get; set; } // Execution order
    public string? Configuration { get; set; } // JSON with step-specific config
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    // Navigation properties
    public CrmWorkflow Workflow { get; set; } = null!;
    public CrmWorkflowStep? NextStep { get; set; }
    public Guid? NextStepId { get; set; }
}
