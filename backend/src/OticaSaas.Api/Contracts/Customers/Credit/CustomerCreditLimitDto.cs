namespace OticaSaas.Api.Contracts.Customers.Credit;

public sealed class CustomerCreditLimitDto
{
    public Guid Id { get; init; }
    public Guid CustomerId { get; init; }

    public decimal CreditLimit { get; init; }
    public bool AllowOverLimit { get; init; }
    public bool RequiresApprovalOverLimit { get; init; }

    public DateOnly? ReviewDate { get; init; }
    public string RiskLevel { get; init; } = "low";

    public bool Active { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
