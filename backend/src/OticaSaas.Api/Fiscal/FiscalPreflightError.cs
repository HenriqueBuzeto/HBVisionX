namespace OticaSaas.Api.Fiscal;

public enum FiscalPreflightCategory
{
    Emitente,
    Serie,
    Provider,
    Produto,
    Pagamento,
    Cliente,
}

public sealed record FiscalPreflightError(
    string Code,
    string Field,
    string UserMessage,
    string SuggestedAction,
    FiscalPreflightCategory Category);
