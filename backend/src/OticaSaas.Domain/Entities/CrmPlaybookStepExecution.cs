namespace OticaSaas.Domain.Entities;

public sealed class CrmPlaybookStepExecution
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid EnrollmentId { get; set; }
    public Guid StepId { get; set; }

    public string Status { get; set; } = "pending"; // pending, scheduled, sent, delivered, read, failed, skipped

    // Message tracking
    public string? Message { get; set; }
    public string? PhoneNumber { get; set; }
    public string? ExternalMessageId { get; set; }

    public DateTimeOffset? ScheduledAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }

    // Human handoff tracking
    public bool RequiresHumanAction { get; set; } = false;
    public Guid? AssignedToUserId { get; set; }
    public DateTimeOffset? AssignedAt { get; set; }

    // ROI tracking
    public Guid? ConversionSaleId { get; set; }
    public decimal? GeneratedRevenue { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    // Navigation properties
    public CrmPlaybookEnrollment Enrollment { get; set; } = null!;
    public CrmPlaybookStep Step { get; set; } = null!;
    public User? AssignedToUser { get; set; }
}
