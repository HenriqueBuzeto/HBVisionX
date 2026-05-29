namespace OticaSaas.Domain.Entities;

public sealed class CrmPlaybook
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string TriggerCondition { get; set; } = string.Empty; // customer_inactive_6m, high_risk, etc.
    public bool IsActive { get; set; } = true;
    public int Priority { get; set; } = 0; // Higher = more priority

    // Protection rules
    public int CooldownDaysPerCustomer { get; set; } = 30;
    public bool RequiresHumanApproval { get; set; } = false;
    public int? QuietHourStart { get; set; } // 0-23
    public int? QuietHourEnd { get; set; } // 0-23

    // Pause on response
    public bool PauseOnCustomerResponse { get; set; } = true;

    // Metrics
    public int TotalEnrollments { get; set; } = 0;
    public int CompletedEnrollments { get; set; } = 0;
    public decimal? GeneratedRevenue { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    // Navigation properties
    public ICollection<CrmPlaybookStep> Steps { get; set; } = new List<CrmPlaybookStep>();
    public ICollection<CrmPlaybookEnrollment> Enrollments { get; set; } = new List<CrmPlaybookEnrollment>();
}
