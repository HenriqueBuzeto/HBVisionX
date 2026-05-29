namespace OticaSaas.Domain.Entities;

public sealed class CrmPlaybookEnrollment
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid PlaybookId { get; set; }
    public Guid CustomerId { get; set; }

    public string Status { get; set; } = "active"; // active, paused, completed, cancelled, failed
    public int CurrentStepIndex { get; set; } = 0;

    public DateTimeOffset EnrolledAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? PausedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public string? PauseReason { get; set; }
    public string? FailureReason { get; set; }

    // Customer response tracking
    public bool CustomerResponded { get; set; } = false;
    public DateTimeOffset? FirstResponseAt { get; set; }

    // ROI tracking
    public Guid? ConversionSaleId { get; set; }
    public decimal? GeneratedRevenue { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    // Navigation properties
    public CrmPlaybook Playbook { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public ICollection<CrmPlaybookStepExecution> StepExecutions { get; set; } = new List<CrmPlaybookStepExecution>();
}
