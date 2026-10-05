using System;

namespace OticaSaas.Domain.Entities;

public class SalesGoalEventLog : AuditableEntity
{
    public Guid SalesGoalId { get; set; }
    
    public string EventType { get; set; } = string.Empty; // CREATED, UPDATED, REALIZED_INCREASED, REALIZED_DECREASED
    public decimal PreviousRealized { get; set; }
    public decimal NewRealized { get; set; }
    public string? Reason { get; set; }
    
    public Guid? SourceSaleId { get; set; }
    public Guid? SourceReturnId { get; set; }
}
