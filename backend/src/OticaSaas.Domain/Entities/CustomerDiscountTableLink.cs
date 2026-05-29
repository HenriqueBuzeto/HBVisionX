namespace OticaSaas.Domain.Entities;

public sealed class CustomerDiscountTableLink : AuditableEntity
{
    public Guid CustomerId { get; set; }
    public Guid DiscountTableId { get; set; }

    public bool Active { get; set; } = true;

    public Customer? Customer { get; set; }
    public DiscountTable? DiscountTable { get; set; }
}
