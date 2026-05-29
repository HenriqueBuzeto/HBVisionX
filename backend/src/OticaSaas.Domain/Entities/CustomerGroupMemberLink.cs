namespace OticaSaas.Domain.Entities;

public sealed class CustomerGroupMemberLink : AuditableEntity
{
    public Guid CustomerId { get; set; }
    public Guid GroupId { get; set; }

    public bool Active { get; set; } = true;

    public Customer? Customer { get; set; }
    public CustomerGroup? CustomerGroup { get; set; }
}
