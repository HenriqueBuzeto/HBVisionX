namespace OticaSaas.Domain.Entities;

public class CashRegister : AuditableEntity
{
    public Guid BranchId { get; set; }

    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "active";

    public Branch? Branch { get; set; }
}
