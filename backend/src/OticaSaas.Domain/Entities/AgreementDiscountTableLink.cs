namespace OticaSaas.Domain.Entities;

public sealed class AgreementDiscountTableLink : AuditableEntity
{
    public Guid AgreementId { get; set; }
    public Guid DiscountTableId { get; set; }

    public bool Active { get; set; } = true;

    public CustomerAgreement? Agreement { get; set; }
    public DiscountTable? DiscountTable { get; set; }
}
