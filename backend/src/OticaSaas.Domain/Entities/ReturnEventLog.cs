using System;

namespace OticaSaas.Domain.Entities;

public class ReturnEventLog : AuditableEntity
{
    public Guid ReturnId { get; set; }
    public Guid BranchId { get; set; }
    public Guid UserId { get; set; }

    public string EventType { get; set; } = string.Empty;
    public string? FromStatus { get; set; }
    public string? ToStatus { get; set; }
    public string? Reason { get; set; }

    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;

    public Return? Return { get; set; }
    public Branch? Branch { get; set; }
    public User? User { get; set; }
}
