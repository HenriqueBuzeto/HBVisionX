using System;

namespace OticaSaas.Domain.Entities;

public class CustomerOpticalPrescription
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public DateOnly? PrescriptionDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? PrescriberName { get; set; }
    public string? PrescriberRegistration { get; set; }
    public string? Notes { get; set; }

    public OpticalEyePrescription? RightEye { get; set; }
    public OpticalEyePrescription? LeftEye { get; set; }

    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
