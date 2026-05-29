namespace OticaSaas.Domain.Entities;

public sealed class CrmAuditLog
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid? AutomationId { get; set; }
    public Guid? WorkflowId { get; set; }
    public Guid? WorkflowStepId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? TriggerSaleId { get; set; }
    public string Action { get; set; } = string.Empty; // workflow_started, step_executed, message_rendered, message_sent, blocked, failed, completed
    public string? Channel { get; set; } // whatsapp, email, sms
    public string? Provider { get; set; } // whatsapp.meta, email.smtp
    public string? BlockReason { get; set; } // consent_denied, silence_window, feature_flag_disabled, template_invalid
    public string? ErrorMessage { get; set; }
    public string? ErrorDetails { get; set; }
    public string? InputData { get; set; } // JSON
    public string? OutputData { get; set; } // JSON
    public string? MessagePreview { get; set; } // Preview of message sent
    public string? Recipient { get; set; } // Phone number or email
    public Guid? ActorUserId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    // Navigation properties
    public CrmAutomation? Automation { get; set; }
    public CrmWorkflow? Workflow { get; set; }
    public CrmWorkflowStep? WorkflowStep { get; set; }
}
