namespace OticaSaas.Domain.Entities;

public class SaleStatusHistory : TenantEntity
{
    public Guid SaleId { get; set; }
    public Guid BranchId { get; set; }

    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = string.Empty;

    public string? Reason { get; set; }

    public DateTimeOffset ChangedAt { get; set; }
    public Guid? ChangedBy { get; set; }

    public Sale? Sale { get; set; }
}
