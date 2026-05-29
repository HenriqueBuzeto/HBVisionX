namespace OticaSaas.Domain.Entities;

public sealed class FiscalSeries : AuditableEntity
{
    public Guid BranchId { get; set; }

    public string Model { get; set; } = "65";
    public int Series { get; set; }
    public int NextNumber { get; set; } = 1;
    public string Environment { get; set; } = "homologation";
    public string Status { get; set; } = "active";

    public Branch? Branch { get; set; }
}
