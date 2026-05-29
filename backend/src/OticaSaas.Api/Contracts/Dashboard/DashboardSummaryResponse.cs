namespace OticaSaas.Api.Contracts.Dashboard;

public sealed class DashboardSummaryResponse
{
    public string Role { get; set; } = "gerente";
    public string Greeting { get; set; } = string.Empty;

    public List<DashboardKpiDto> StrategicKpis { get; set; } = new();
    public List<DashboardKpiDto> OperationalKpis { get; set; } = new();

    public List<DashboardChartPointDto> SalesEvolution { get; set; } = new();
    public List<DashboardChartPointDto> MonthlyComparison { get; set; } = new();
    public List<DashboardChartPointDto> PaymentMix { get; set; } = new();
    public List<DashboardChartPointDto> TopCategories { get; set; } = new();

    public DashboardGoalProgressDto GoalProgress { get; set; } = new();

    public List<DashboardAlertDto> Alerts { get; set; } = new();
    public List<DashboardRecentSaleDto> RecentSales { get; set; } = new();
}
