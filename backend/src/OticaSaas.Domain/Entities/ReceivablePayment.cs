namespace OticaSaas.Domain.Entities;

public sealed class ReceivablePayment : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public DateTimeOffset PaymentDate { get; set; }
    public decimal AmountPaid { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public Guid? CashSessionId { get; set; }
    public Guid? TerminalId { get; set; }

    public Customer? Customer { get; set; }
    public CashSession? CashSession { get; set; }
    public ICollection<ReceivablePaymentAllocation> Allocations { get; set; } = new List<ReceivablePaymentAllocation>();
}
