namespace OticaSaas.Domain.Entities;

public class CashMovement : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid CashSessionId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public Guid? TerminalId { get; set; }
    public Guid? CorrelationId { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    public CashSession CashSession { get; set; } = null!;
}
