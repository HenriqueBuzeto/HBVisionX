namespace OticaSaas.Domain.Entities;

public class Commission : TenantEntity
{
    public Guid SellerProfileId { get; set; }
    public Guid SaleId { get; set; }
    public Guid? SaleItemId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? ProductCategoryId { get; set; }
    public Guid? ProductBrandId { get; set; }
    
    // Valores base
    public decimal BaseAmount { get; set; }
    public decimal CommissionPercent { get; set; }
    public decimal CommissionAmount { get; set; }
    
    // Tipo de comissão
    public string? CommissionType { get; set; } // "sale", "item", "category", "brand", "goal"
    
    // Status
    public string? Status { get; set; } // "pending", "blocked", "paid", "refunded"
    
    // Meta relacionada (se for comissão por meta)
    public Guid? GoalId { get; set; }
    public decimal? GoalAchievedPercent { get; set; }
    
    // Estorno
    public Guid? RefundedSaleId { get; set; }
    public DateTimeOffset? RefundedAt { get; set; }
    public string? RefundReason { get; set; }
    
    // Bloqueio
    public string? BlockedReason { get; set; }
    public DateTimeOffset? BlockedAt { get; set; }
    
    // Pagamento
    public DateTimeOffset? PaidAt { get; set; }
    public Guid? PaymentTransactionId { get; set; }
    
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    
    // Navigation properties
    public SellerProfile? SellerProfile { get; set; }
    public Sale? Sale { get; set; }
    public SaleItem? SaleItem { get; set; }
    public Product? Product { get; set; }
    public ProductCategory? ProductCategory { get; set; }
    public ProductBrand? ProductBrand { get; set; }
}
