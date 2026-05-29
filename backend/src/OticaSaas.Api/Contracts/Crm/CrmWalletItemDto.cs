namespace OticaSaas.Api.Contracts.Crm;

public sealed class CrmWalletItemDto
{
    public Guid CustomerId { get; set; }
    public string? CustomerCode { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? BranchName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? LastPurchase { get; set; }
    public decimal TotalSpent { get; set; }
    public int PurchaseCount { get; set; }
    public string Temperature { get; set; } = "cold";
    public string Status { get; set; } = "active";
    public int? DaysSinceLastPurchase { get; set; }
    public bool HasOpenQuote { get; set; }
    public int? PrescriptionDueInDays { get; set; }
    public string[] Tags { get; set; } = [];
}
