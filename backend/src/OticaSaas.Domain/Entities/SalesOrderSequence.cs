using System;

namespace OticaSaas.Domain.Entities;

public class SalesOrderSequence : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }

    public int Year { get; set; }

    public int NextNumber { get; set; } = 1;
    
    // e.g. "SO" or "PV"
    public string Prefix { get; set; } = "PV";
}
