namespace OticaSaas.Domain.Entities;

public sealed class CustomerAgreementLink : AuditableEntity
{
    public Guid CustomerId { get; set; }
    public Guid AgreementId { get; set; }

    public string? CardNumber { get; set; }
    public DateOnly? ValidUntil { get; set; }

    public bool IsPrimary { get; set; }

    public bool Active { get; set; } = true;

    public Customer? Customer { get; set; }
    public CustomerAgreement? Agreement { get; set; }
}
