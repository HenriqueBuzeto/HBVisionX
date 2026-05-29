namespace OticaSaas.Api.Contracts.Finance;

public sealed class CreateCashMovementRequest
{
    public string? Origin { get; set; }
    public string? Type { get; set; }
    public string? PaymentMethod { get; set; }

    public long? GrossCents { get; set; }
    public long? DiscountCents { get; set; }
    public long? IncreaseCents { get; set; }
    public long? InterestCents { get; set; }
    public long? FineCents { get; set; }
    public long? AbatementCents { get; set; }

    public string? Note { get; set; }
    public object? Reference { get; set; }
}
