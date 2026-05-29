namespace OticaSaas.Api.Contracts.Dashboard;

public sealed class IndicatorsResponse
{
    public string Role { get; set; } = "gerente";
    public string Title { get; set; } = "Indicadores";
    public string Subtitle { get; set; } = string.Empty;

    public List<DashboardKpiDto> Kpis { get; set; } = new();

    public List<DashboardChartPointDto> OverdueTrend { get; set; } = new();
    public List<DashboardChartPointDto> ServiceOrdersByStage { get; set; } = new();

    public List<object> OverdueAccounts { get; set; } = new();
    public List<object> ServiceOrders { get; set; } = new();
    public List<object> CriticalStock { get; set; } = new();
}
