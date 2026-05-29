namespace OticaSaas.Domain.Entities;

public class ProductCategory : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }

    public ProductCategory? Parent { get; set; }
}
