namespace OticaSaas.Api.Contracts.Finance;

public sealed class FinanceTotalsDto
{
    public Dictionary<string, long> ByMethodCents { get; set; } = new();
    public long GrossInCents { get; set; }
    public long GrossOutCents { get; set; }
    public long NetCents { get; set; }
}
