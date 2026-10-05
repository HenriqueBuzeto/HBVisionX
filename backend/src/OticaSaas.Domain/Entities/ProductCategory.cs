namespace OticaSaas.Domain.Entities;

public class ProductCategory : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string NodeType { get; set; } = "CATEGORY"; // GROUP, CATEGORY, SUBGROUP
    public int SortOrder { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
    public Guid? ParentId { get; set; }

    public ProductCategory? Parent { get; set; }
    public ICollection<ProductCategory> Children { get; set; } = new List<ProductCategory>();
}
