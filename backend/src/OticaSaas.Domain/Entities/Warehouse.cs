using System;

namespace OticaSaas.Domain.Entities;

public class Warehouse : AuditableEntity
{
    public Guid BranchId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "STANDARD"; // STANDARD, QUARANTINE
    public bool IsActive { get; set; } = true;

    public Branch? Branch { get; set; }
}
