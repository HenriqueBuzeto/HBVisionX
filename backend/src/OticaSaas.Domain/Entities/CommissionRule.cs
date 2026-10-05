using System;

namespace OticaSaas.Domain.Entities;

public class CommissionRule : AuditableEntity
{
    public Guid BranchId { get; set; }
    
    public string RuleType { get; set; } = Constants.CommissionConstants.RuleType.Default;
    public string Name { get; set; } = string.Empty;
    
    // Optional specific filters
    public Guid? SellerId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? ProductCategoryId { get; set; }
    public Guid? ProductBrandId { get; set; }
    
    public decimal Percentage { get; set; }
    public decimal? FixedAmount { get; set; }
    
    public DateTimeOffset ValidFrom { get; set; }
    public DateTimeOffset? ValidUntil { get; set; }
    public int Priority { get; set; } = 0;
    
    public bool IsActive { get; set; } = true;
    
    public Branch? Branch { get; set; }
    public User? Seller { get; set; }
}
