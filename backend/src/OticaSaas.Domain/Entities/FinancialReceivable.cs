namespace OticaSaas.Domain.Entities;

public sealed class FinancialReceivable : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid? CustomerId { get; set; }

    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }

    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly? PaidDate { get; set; }

    public string Status { get; set; } = "open";
    public string Source { get; set; } = "manual";

    public Branch? Branch { get; set; }
    public Customer? Customer { get; set; }
}
