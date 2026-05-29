namespace OticaSaas.Domain.Entities;

public sealed class CrmPlaybookStep
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid PlaybookId { get; set; }

    public int Order { get; set; } // Execution order (0, 1, 2, ...)
    public int DayOffset { get; set; } // Days from enrollment to execute this step (0, 3, 7, 10...)

    public string Type { get; set; } = string.Empty; // message, delay, condition, human_handoff
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    // Message configuration
    public string? MessageTemplate { get; set; }
    public bool UseNbaMessage { get; set; } = false; // Use Next Best Action for message
    public string? Channel { get; set; } // whatsapp, phone, email

    // Human handoff configuration
    public bool RequiresHumanAction { get; set; } = false;
    public string? AssignmentInstruction { get; set; }

    // Condition configuration
    public string? ConditionExpression { get; set; } // JSON with condition logic

    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    // Navigation properties
    public CrmPlaybook Playbook { get; set; } = null!;
    public ICollection<CrmPlaybookStepExecution> Executions { get; set; } = new List<CrmPlaybookStepExecution>();
}
