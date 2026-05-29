namespace OticaSaas.Api.Contracts.Finance;

public sealed class CashSessionListResponse
{
    public List<CashSessionDto> Items { get; set; } = new();
}
