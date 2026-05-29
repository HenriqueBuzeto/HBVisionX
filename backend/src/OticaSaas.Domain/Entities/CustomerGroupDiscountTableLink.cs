namespace OticaSaas.Domain.Entities;

public sealed class CustomerGroupDiscountTableLink : AuditableEntity
{
    public Guid CustomerGroupId { get; set; }
    public Guid DiscountTableId { get; set; }

    public bool Active { get; set; } = true;

    public CustomerGroup? CustomerGroup { get; set; }
    public DiscountTable? DiscountTable { get; set; }
}
