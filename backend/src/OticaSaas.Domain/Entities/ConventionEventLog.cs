using System;

namespace OticaSaas.Domain.Entities;

public class ConventionEventLog : AuditableEntity
{
    public Guid ConventionId { get; set; }
    
    public string EventType { get; set; } = string.Empty; // e.g., CREATED, UPDATED, STATUS_CHANGED, USAGE_APPLIED
    public string? Reason { get; set; }
    
    public Guid? RelatedMemberId { get; set; }
    public Guid? RelatedSaleId { get; set; }
    
    public Convention? Convention { get; set; }
}
