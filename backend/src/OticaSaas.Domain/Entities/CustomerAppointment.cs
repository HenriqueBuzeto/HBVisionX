using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class CustomerAppointment
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? DoctorId { get; set; }
    
    public Guid? WorkOrderId { get; set; }

    [Required]
    [MaxLength(50)]
    public string AppointmentType { get; set; } = "exam"; // exam, glasses_adjustment, checkup

    public DateTimeOffset ScheduledAt { get; set; }
    public int DurationMinutes { get; set; } = 30;

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "scheduled"; // scheduled, confirmed, cancelled, completed

    public string? Notes { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }
    public Guid? CancelledByCustomerId { get; set; }
    public string? CancellationReason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public Customer? Customer { get; set; }
    public Branch? Branch { get; set; }
    public Doctor? Doctor { get; set; }
}
