namespace OticaSaas.Domain.Entities;

public class Sale : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? DoctorId { get; set; }
    public Guid? SellerUserId { get; set; }
    public Guid? SellerProfileId { get; set; }

    public Guid? CashSessionId { get; set; }

    public string? SaleNumber { get; set; }

    public string Type { get; set; } = "sale";
    public string Status { get; set; } = "completed";

    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }

    public decimal TotalAmount { get; set; }

    public string? Notes { get; set; }
    public DateTimeOffset? SoldAt { get; set; }

    public Branch? Branch { get; set; }
    public Customer? Customer { get; set; }
    public Doctor? Doctor { get; set; }
    public User? SellerUser { get; set; }
    public SellerProfile? SellerProfile { get; set; }

    public CashSession? CashSession { get; set; }

    public List<SaleItem> Items { get; set; } = new();
}
