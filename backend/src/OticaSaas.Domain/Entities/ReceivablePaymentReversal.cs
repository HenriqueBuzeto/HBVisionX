namespace OticaSaas.Domain.Entities;

public sealed class ReceivablePaymentReversal : AuditableEntity
{
    public Guid ReceivablePaymentId { get; set; }
    public DateTimeOffset ReversalDate { get; set; }
    public decimal ReversedAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public Guid? AuthorizedById { get; set; }

    public ReceivablePayment? ReceivablePayment { get; set; }
}
