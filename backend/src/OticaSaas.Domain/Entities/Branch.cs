namespace OticaSaas.Domain.Entities;

public class Branch : BaseEntity, OticaSaas.Domain.Common.ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Cnpj { get; set; }
    public string? Address { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public ICollection<CashSession> CashSessions { get; set; } = [];
    public ICollection<StockMovement> StockMovements { get; set; } = [];
    public ICollection<BranchSubscription> Subscriptions { get; set; } = [];

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int MaxAppointmentsPerSlot { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int AppointmentSlotMinutes { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int MinRescheduleHours { get; set; }
}
