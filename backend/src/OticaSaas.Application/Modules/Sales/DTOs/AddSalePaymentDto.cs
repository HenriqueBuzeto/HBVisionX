namespace OticaSaas.Application.Modules.Sales.DTOs;

public record AddSalePaymentDto
{
    public Guid? CashSessionId { get; init; }
    public required string Method { get; init; }
    public required decimal Amount { get; init; }
    public string? ProviderRef { get; init; }
    public string? Notes { get; init; }
}
