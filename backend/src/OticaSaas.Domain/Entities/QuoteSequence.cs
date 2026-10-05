using System;

namespace OticaSaas.Domain.Entities;

public class QuoteSequence
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public int Year { get; set; }
    public long CurrentValue { get; set; }
}
