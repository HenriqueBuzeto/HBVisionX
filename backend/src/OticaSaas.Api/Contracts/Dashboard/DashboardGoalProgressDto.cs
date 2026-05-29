namespace OticaSaas.Api.Contracts.Dashboard;

public sealed class DashboardGoalProgressDto
{
    public string Label { get; set; } = "Meta";
    public decimal Current { get; set; }
    public decimal Target { get; set; }
    public string? Unit { get; set; }
}
