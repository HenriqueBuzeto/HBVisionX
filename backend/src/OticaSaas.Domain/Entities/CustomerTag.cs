using OticaSaas.Domain.Common;

namespace OticaSaas.Domain.Entities;

public class CustomerTag : BaseEntity, IAuditable, ISoftDelete
{
    public Guid TenantId { get; set; }
    
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string? Description { get; set; }
    
    public bool IsActive { get; set; } = true;
    public int Order { get; set; } = 0;
    
    // IAuditable
    public Guid CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    
    // ISoftDelete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
    
    // Navigation properties
    public ICollection<Customer> Customers { get; set; } = [];
}
