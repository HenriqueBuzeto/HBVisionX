namespace OticaSaas.Domain.Entities;

public class Supplier : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Document { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string? Contact { get; set; }
    public ICollection<Product> Products { get; set; } = [];
    public ICollection<Frame> Frames { get; set; } = [];
    public ICollection<PurchaseOrder> PurchaseOrders { get; set; } = [];
    public string? Address { get; set; }
    public string[]? Tags { get; set; }
    public string? Notes { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool Active { get => !DeletedAt.HasValue; }
    
    // Now mapped properties
    public string? StateRegistration { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? ContactName { get; set; }
    public string? SupplierType { get; set; }
}
