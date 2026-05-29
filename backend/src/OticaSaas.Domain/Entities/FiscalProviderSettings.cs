namespace OticaSaas.Domain.Entities;

public sealed class FiscalProviderSettings : AuditableEntity
{
    public Guid BranchId { get; set; }

    public string ProviderType { get; set; } = "fake";
    public string Environment { get; set; } = "homologation";

    public string? BaseUrl { get; set; }
    public string? ApiKey { get; set; }

    public string Status { get; set; } = "active";

    public Branch? Branch { get; set; }
}
