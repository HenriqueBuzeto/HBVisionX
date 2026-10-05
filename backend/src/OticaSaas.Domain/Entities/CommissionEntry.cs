using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class CommissionEntry : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid SellerId { get; set; }
    public Guid SaleId { get; set; }
    public Guid SaleItemId { get; set; }
    public Guid? AppliedRuleId { get; set; }
    
    public string IdempotencyKey { get; set; } = string.Empty; // Prevent duplicate generation from same SaleItem
    
    public decimal EligibleNetValue { get; set; }
    public decimal AppliedPercentage { get; set; }
    public decimal OriginalCommissionAmount { get; set; }
    
    public decimal AdjustedAmount { get; set; } // Sum of adjustments
    public decimal NetCommissionAmount { get; set; } // Original - Adjusted
    
    public decimal PaidAmount { get; set; }
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal NetAmount { get; set; }
    
    public string Status { get; set; } = Constants.CommissionConstants.EntryStatus.Pending;
    public string CompetencyPeriod { get; set; } = string.Empty; // Format YYYY-MM
    
    public long Version { get; set; } = 1;
    
    public Branch? Branch { get; set; }
    public User? Seller { get; set; }
    public Sale? Sale { get; set; }
    public SaleItem? SaleItem { get; set; }
    public CommissionRule? AppliedRule { get; set; }
    
    private readonly List<CommissionAdjustment> _adjustments = new();
    public IReadOnlyCollection<CommissionAdjustment> Adjustments => _adjustments.AsReadOnly();
    
    public void AddAdjustment(CommissionAdjustment adjustment)
    {
        _adjustments.Add(adjustment);
    }
}
