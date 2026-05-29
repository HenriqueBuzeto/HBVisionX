namespace OticaSaas.Api.Contracts.Dashboard;

public sealed class DashboardChartPointDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public decimal? Value2 { get; set; }
}
