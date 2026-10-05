namespace OticaSaas.Domain.Entities;

public sealed class ReceivablePaymentAllocation : TenantEntity
{
    public Guid ReceivablePaymentId { get; set; }
    public Guid FinancialReceivableId { get; set; }
    public decimal AllocatedAmount { get; set; }
    public decimal PreviousRemainingAmount { get; set; }
    public decimal NewRemainingAmount { get; set; }

    public ReceivablePayment? ReceivablePayment { get; set; }
    public FinancialReceivable? FinancialReceivable { get; set; }
}
