using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Modules.SalesGoals.DTOs;

public class SalesGoalDto
{
    public Guid Id { get; set; }
    public Guid? BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public Guid? SellerId { get; set; }
    public string SellerName { get; set; } = string.Empty;
    public string CompetencyPeriod { get; set; } = string.Empty;
    public decimal TargetAmount { get; set; }
    public decimal RealizedAmount { get; set; }
    public decimal AchievedPercentage { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset? ValidFrom { get; set; }
    public DateTimeOffset? ValidUntil { get; set; }
    public long Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public List<SalesGoalEventLogDto> Events { get; set; } = new();
}

public class SalesGoalEventLogDto
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public decimal PreviousRealized { get; set; }
    public decimal NewRealized { get; set; }
    public string? Reason { get; set; }
    public Guid? SourceSaleId { get; set; }
    public Guid? SourceReturnId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class SalesGoalSummaryKpiDto
{
    public decimal TotalTargetAmount { get; set; }
    public decimal TotalRealizedAmount { get; set; }
    public decimal OverallAchievedPercentage { get; set; }
    public int TotalGoalsCount { get; set; }
    public int AchievedGoalsCount { get; set; } // Goals where Realized >= Target
}

public class GetSalesGoalsListResult
{
    public List<SalesGoalDto> Items { get; set; } = new();
    public SalesGoalSummaryKpiDto Kpis { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

