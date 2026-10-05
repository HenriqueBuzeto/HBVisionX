using System;

namespace OticaSaas.Domain.Entities;

public class ConventionRule : AuditableEntity
{
    public Guid ConventionId { get; set; }
    
    public string RuleName { get; set; } = string.Empty;
    
    public decimal? DiscountPercentage { get; set; }
    public decimal? DiscountFixedAmount { get; set; }
    
    public decimal? MaxDiscountLimitAmount { get; set; }
    
    // Optional specific filters if infrastructure allows
    public Guid? ProductCategoryId { get; set; }
    public Guid? ProductId { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    public Convention? Convention { get; set; }
}
