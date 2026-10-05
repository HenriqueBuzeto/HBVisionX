using System;

namespace OticaSaas.Domain.Entities;

public class SalesOrderEventLog : AuditableEntity
{
    public Guid SalesOrderId { get; set; }
    public SalesOrder? SalesOrder { get; set; }

    public string EventType { get; set; } = string.Empty; // e.g. "CREATED", "STATUS_CHANGED", "CONVERTED"
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    
    public string? Reason { get; set; }
    public Guid? UserId { get; set; } // The user who triggered the event
    public User? User { get; set; }
}
