using System;

namespace OticaSaas.Domain.Entities;

public class QuoteEventLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid QuoteId { get; set; }
    public QuoteEventType EventType { get; set; }
    public Guid UserId { get; set; }
    public Guid BranchId { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    
    public string? FromStatus { get; set; }
    public string? ToStatus { get; set; }
    public string? Reason { get; set; }
    
    // JSONb for structured diffs (e.g. ValidUntil extension)
    public string? Metadata { get; set; }

    public Quote? Quote { get; set; }
}
