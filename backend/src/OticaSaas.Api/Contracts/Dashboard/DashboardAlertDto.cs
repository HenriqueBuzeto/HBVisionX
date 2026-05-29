namespace OticaSaas.Api.Contracts.Dashboard;

public sealed class DashboardAlertDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string Level { get; set; } = "info";
}
