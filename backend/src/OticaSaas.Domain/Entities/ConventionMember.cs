using System;

namespace OticaSaas.Domain.Entities;

public class ConventionMember : AuditableEntity
{
    public Guid ConventionId { get; set; }
    public Guid CustomerId { get; set; }
    
    public string RegistrationCode { get; set; } = string.Empty; // Matrícula
    
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? ValidFrom { get; set; }
    public DateTimeOffset? ValidUntil { get; set; }
    
    public Convention? Convention { get; set; }
    public Customer? Customer { get; set; }
}
