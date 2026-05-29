namespace OticaSaas.Api.Contracts.Finance;

public sealed class CashMovementDto
{
    public string Id { get; set; } = string.Empty;
    public string SessionId { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public string CreatedByUserId { get; set; } = string.Empty;
    public string Origin { get; set; } = "manual";
    public string Type { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;

    public long GrossCents { get; set; }
    public long DiscountCents { get; set; }
    public long IncreaseCents { get; set; }
    public long InterestCents { get; set; }
    public long FineCents { get; set; }
    public long AbatementCents { get; set; }
    public long NetCents { get; set; }

    public string? Note { get; set; }
    public object? Reference { get; set; }
    public string Status { get; set; } = "active";
    public List<object> Audit { get; set; } = new();
}
