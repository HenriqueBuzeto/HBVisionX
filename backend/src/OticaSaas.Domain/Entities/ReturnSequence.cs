using System;

namespace OticaSaas.Domain.Entities;

public class ReturnSequence : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }

    public int Year { get; set; }
    public int NextNumber { get; set; } = 1;
    public string Prefix { get; set; } = "RET";
}
