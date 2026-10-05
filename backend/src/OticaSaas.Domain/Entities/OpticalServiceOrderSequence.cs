using System;

namespace OticaSaas.Domain.Entities;

public class OpticalServiceOrderSequence
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public int Year { get; set; }
    public int LastNumber { get; set; }
}
