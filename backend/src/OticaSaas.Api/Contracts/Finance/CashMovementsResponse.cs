namespace OticaSaas.Api.Contracts.Finance;

public sealed class CashMovementsResponse
{
    public List<CashMovementDto> Items { get; set; } = new();
    public FinanceTotalsDto Totals { get; set; } = new();
}
