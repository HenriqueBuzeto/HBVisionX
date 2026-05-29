namespace OticaSaas.Api.Contracts.Crm;

public sealed class CrmWalletResponse
{
    public List<CrmWalletItemDto> Items { get; set; } = new();
}
