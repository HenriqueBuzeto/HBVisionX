namespace OticaSaas.Domain.Entities;

public sealed class CrmAutomationExecution
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid AutomationId { get; set; }
    public Guid WorkflowStepId { get; set; }
    public string Status { get; set; } = "pending"; // pending, running, completed, failed, retrying
    public string? StepType { get; set; } // delay, message, condition, action
    public string? InputData { get; set; } // JSON with input data
    public string? OutputData { get; set; } // JSON with output data
    public string? ErrorMessage { get; set; }
    public string? ErrorDetails { get; set; } // Detailed error stack trace or provider error response
    public int RetryCount { get; set; } = 0;
    public int MaxRetries { get; set; } = 3;
    public DateTimeOffset? NextRetryAt { get; set; }
    public string? BlockReason { get; set; } // Reason if execution was blocked (consent, silence_window, feature_flag)
    public string? ProviderUsed { get; set; } // Which provider was used (whatsapp.meta, email.smtp, etc.)
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public TimeSpan? Duration { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    // Navigation properties
    public CrmAutomation Automation { get; set; } = null!;
}
