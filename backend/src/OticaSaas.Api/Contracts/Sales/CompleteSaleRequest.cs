namespace OticaSaas.Api.Contracts.Sales;

public sealed class CompleteSaleRequest
{
    public string? IdempotencyKey { get; set; }
}
