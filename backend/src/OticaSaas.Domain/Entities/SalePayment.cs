namespace OticaSaas.Domain.Entities;

public class SalePayment : TenantEntity
{
    public Guid SaleId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? CashSessionId { get; set; }

    public string Method { get; set; } = "pix";
    public decimal Amount { get; set; }
    public DateTimeOffset PaidAt { get; set; }

    public string? ProviderRef { get; set; }
    public string? Notes { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    public Sale? Sale { get; set; }
    public CashSession? CashSession { get; set; }
}
