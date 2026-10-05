namespace OticaSaas.Application.Modules.Sales.DTOs;

public record SalePaymentDto
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public Guid SaleId { get; init; }
    public Guid BranchId { get; init; }
    public Guid? CashSessionId { get; init; }
    public string Method { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public DateTimeOffset PaidAt { get; init; }
    public string? ProviderRef { get; init; }
    public string? Notes { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public Guid? CreatedBy { get; init; }
}
