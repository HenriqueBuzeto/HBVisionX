namespace OticaSaas.Api.Contracts.Dashboard;

public sealed class DashboardKpiDto
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = "0";
    public string? Delta { get; set; }
    public string? Trend { get; set; }
    public string? Tone { get; set; }
    public string? ComparisonLabel { get; set; }
    public string? ComparisonValue { get; set; }
    public List<int>? Sparkline { get; set; }
}
