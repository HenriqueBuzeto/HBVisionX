namespace OticaSaas.Api.Contracts.Dashboard;

public sealed class PendingOrdersResponse
{
    public PendingOrdersKpisResponse Kpis { get; set; } = new();
    public List<DashboardChartPointDto> ByStage { get; set; } = new();
    public List<object> Orders { get; set; } = new();
}

public sealed class PendingOrdersKpisResponse
{
    public int Total { get; set; }
    public int Late { get; set; }
    public int DueToday { get; set; }
    public int ReadyPickup { get; set; }
}
