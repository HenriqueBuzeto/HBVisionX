using System;

namespace OticaSaas.Domain.Services;

public record StockOperationClassificationResult
{
    public bool IsAllowed { get; init; }
    public string Classification { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public bool RequiresFiscalDocument { get; init; }
    public string RecommendedFiscalOperation { get; init; } = string.Empty;
    public string BlockReason { get; init; } = string.Empty;
    public string OriginCnpj { get; init; } = string.Empty;
    public string DestinationCnpj { get; init; } = string.Empty;
    public string OriginCnpjRoot { get; init; } = string.Empty;
    public string DestinationCnpjRoot { get; init; } = string.Empty;
}
