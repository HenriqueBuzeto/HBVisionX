namespace OticaSaas.Domain.Entities;

public sealed class CrmWorkflow
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string TriggerEvent { get; set; } = string.Empty; // SALE_COMPLETED, GLASSES_DELIVERED, RECIPE_EXPIRING, etc.
    public bool IsActive { get; set; } = true;
    public int Priority { get; set; } = 0; // Higher = more priority
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? StoppedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    // Navigation properties
    public ICollection<CrmWorkflowStep> Steps { get; set; } = new List<CrmWorkflowStep>();
    public ICollection<CrmAutomation> Automations { get; set; } = new List<CrmAutomation>();
}
