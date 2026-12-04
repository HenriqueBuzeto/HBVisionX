using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Modules.Commissions.DTOs;

public class CommissionEntryDto
{
    public Guid Id { get; set; }
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public Guid SellerId { get; set; }
    public string SellerName { get; set; } = string.Empty;
    public Guid SaleId { get; set; }
    public string SaleNumber { get; set; } = string.Empty;
    public Guid SaleItemId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal EligibleNetValue { get; set; }
    public decimal AppliedPercentage { get; set; }
    public decimal OriginalCommissionAmount { get; set; }
    public decimal AdjustedAmount { get; set; }
    public decimal NetCommissionAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string CompetencyPeriod { get; set; } = string.Empty;
    public DateTimeOffset SoldAt { get; set; }
    public List<CommissionAdjustmentDto> Adjustments { get; set; } = new();
}

public class CommissionAdjustmentDto
{
    public Guid Id { get; set; }
    public string AdjustmentType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? Reason { get; set; }
    public Guid? SourceReturnId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class CommissionSummaryKpiDto
{
    public decimal TotalEarned { get; set; }
    public decimal TotalPending { get; set; }
    public decimal TotalApproved { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal TotalAdjusted { get; set; }
    public decimal TotalNetPayable { get; set; }
    public int TotalEntries { get; set; }
}

public class GetCommissionsListResult
{
    public List<CommissionEntryDto> Items { get; set; } = new();
    public CommissionSummaryKpiDto Kpis { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

