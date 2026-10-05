namespace OticaSaas.Application.Modules.Sales.DTOs;

public record CompleteSaleDto
{
    public required string IdempotencyKey { get; init; }
    public string? SaleNumber { get; init; }
    public long Version { get; init; }
}
