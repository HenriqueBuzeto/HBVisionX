using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public sealed class AcquirerReconciliationGroup : AuditableEntity
{
    public Guid BranchId { get; set; }
    public string Notes { get; set; } = string.Empty;
    public bool IsAutoReconciled { get; set; }
    public Guid ReconciledBy { get; set; }
    public DateTimeOffset ReconciledAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsReversed { get; set; }
    public DateTimeOffset? ReversedAt { get; set; }
    public Guid? ReversedBy { get; set; }
    public string? ReverseReason { get; set; }

    public Branch? Branch { get; set; }
    public ICollection<AcquirerReconciliationLink> Links { get; set; } = new List<AcquirerReconciliationLink>();
}
