namespace OticaSaas.Api.Contracts.Dashboard;

public sealed class DashboardRecentSaleDto
{
    public string Id { get; set; } = string.Empty;
    public string Customer { get; set; } = string.Empty;
    public string Seller { get; set; } = string.Empty;
    public string Branch { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string Status { get; set; } = "concluida";
    public string CreatedAt { get; set; } = string.Empty;
}
