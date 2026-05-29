namespace OticaSaas.Domain.Entities;

public sealed class CustomerCreditLimit : AuditableEntity
{
    public Guid CustomerId { get; set; }

    public decimal CreditLimit { get; set; }
    public bool AllowOverLimit { get; set; }
    public bool RequiresApprovalOverLimit { get; set; }

    public DateOnly? ReviewDate { get; set; }
    public string RiskLevel { get; set; } = "low";

    public bool Active { get; set; } = true;

    public Customer? Customer { get; set; }
}
