using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Services.Reports.Dtos;

public sealed record ReportFilterDto(
    Guid TenantId,
    Guid? BranchId = null,
    DateOnly? StartDate = null,
    DateOnly? EndDate = null,
    string? SearchTerm = null,
    string? Status = null,
    Guid? CustomerId = null,
    Guid? SupplierId = null,
    Guid? SellerId = null,
    Guid? CategoryId = null,
    Guid? BankAccountId = null,
    int PageNumber = 1,
    int PageSize = 50,
    string? SortField = null,
    string? SortDirection = "asc"
);

public sealed record PagedReportResultDto<TItem, TSummary>(
    int PageNumber,
    int PageSize,
    int TotalRecords,
    int TotalPages,
    TSummary Summary,
    IReadOnlyList<TItem> Items
);

// Report 1: Aging de Contas a Receber
public sealed record AgingReceivableItemDto(
    Guid Id,
    string ReceivableNumber,
    string Description,
    Guid? CustomerId,
    string CustomerName,
    decimal OriginalAmount,
    decimal RemainingAmount,
    DateOnly DueDate,
    DateOnly IssueDate,
    string Status,
    int DaysOverdue,
    string AgingBucket, // "Current", "1-30D", "31-60D", "61-90D", "90D+"
    Guid BranchId,
    string BranchName
);

public sealed record AgingReceivableSummaryDto(
    decimal TotalReceivable,
    decimal TotalOverdue,
    decimal CurrentAmount,
    decimal Aging1To30,
    decimal Aging31To60,
    decimal Aging61To90,
    decimal Aging90Plus,
    int TotalRecords
);

// Report 2: Aging de Contas a Pagar
public sealed record AgingPayableItemDto(
    Guid Id,
    string PayableNumber,
    string Description,
    Guid? SupplierId,
    string SupplierName,
    decimal OriginalAmount,
    decimal RemainingAmount,
    DateOnly DueDate,
    DateOnly IssueDate,
    string Status,
    int DaysOverdue,
    string AgingBucket, // "Current", "1-30D", "31-60D", "61-90D", "90D+"
    Guid BranchId,
    string BranchName
);

public sealed record AgingPayableSummaryDto(
    decimal TotalPayable,
    decimal TotalOverdue,
    decimal CurrentAmount,
    decimal Aging1To30,
    decimal Aging31To60,
    decimal Aging61To90,
    decimal Aging90Plus,
    decimal TotalDiscountsAvailable,
    int TotalRecords
);

// Report 3: Extrato Financeiro Consolidado
public sealed record ConsolidatedStatementItemDto(
    Guid Id,
    DateTimeOffset MovementDate,
    string Description,
    string Type, // "INFLOW", "OUTFLOW"
    string Category,
    decimal Amount,
    Guid? BankAccountId,
    string AccountName,
    string Origin,
    Guid BranchId,
    string BranchName
);

public sealed record ConsolidatedStatementSummaryDto(
    decimal TotalInflows,
    decimal TotalOutflows,
    decimal NetCashFlow,
    decimal InitialBalance,
    decimal FinalBalance,
    int TotalRecords
);

// Report 4: Divergências de Conciliação
public sealed record ReconciliationDivergenceItemDto(
    Guid Id,
    string Source, // "BANK", "ACQUIRER"
    DateOnly TransactionDate,
    string Description,
    decimal ExpectedAmount,
    decimal ActualAmount,
    decimal DiscrepancyAmount,
    string DiscrepancyType, // "MDR_MISMATCH", "UNMATCHED_ITEM", "DATE_SHIFT"
    int DaysPending,
    string Status, // "PENDING", "RESOLVED"
    Guid? BranchId,
    string BranchName
);

public sealed record ReconciliationDivergenceSummaryDto(
    int TotalUnreconciledBankItems,
    int TotalUnreconciledAcquirerItems,
    decimal TotalMdrDiscrepancyAmount,
    decimal TotalPendingAmount,
    int TotalRecords
);

// Report 5: Produção Comercial & Comissões
public sealed record CommercialProductivityItemDto(
    Guid SellerId,
    string SellerName,
    int TotalSalesCount,
    decimal TotalSalesAmount,
    decimal AverageTicket,
    decimal SalesGoalAmount,
    decimal GoalAchievementPercent,
    decimal CommissionAmount,
    string CommissionStatus,
    Guid BranchId,
    string BranchName
);

public sealed record CommercialProductivitySummaryDto(
    decimal TotalSalesAmount,
    decimal TotalCommissionAmount,
    int TotalSalesCount,
    decimal OverallAverageTicket,
    decimal OverallGoalAchievementPercent,
    int TotalRecords
);

public record CommissionReportItemDto(
    Guid SellerId,
    string SellerName,
    string SaleNumber,
    DateOnly SaleDate,
    decimal SaleAmount,
    decimal CommissionRate,
    decimal GrossCommissionAmount,
    decimal DiscountDeduction,
    decimal NetCommissionAmount,
    string Status,
    string BranchName
);
public record CommissionReportSummaryDto(
    int TotalSellers,
    decimal TotalSalesAmount,
    decimal TotalNetCommission,
    decimal TotalPaid,
    decimal TotalPending
);

public record CardReconciliationReportItemDto(
    string BatchId,
    string NsuAuthorization,
    string CardBrand,
    string SaleNumber,
    DateOnly SaleDate,
    DateOnly ExpectedDate,
    DateOnly? SettlementDate,
    decimal GrossAmount,
    decimal ExpectedFee,
    decimal ChargedFee,
    decimal FeeDiscrepancy,
    string Status,
    string BranchName
);
public record CardReconciliationReportSummaryDto(
    int TotalTransactions,
    decimal TotalGrossAmount,
    decimal TotalSettledAmount,
    decimal TotalPendingAmount,
    decimal TotalExpectedFees,
    decimal TotalChargedFees,
    decimal TotalFeeDiscrepancy,
    int TotalRecords
);

// Report 6: Rentabilidade de Vendas & Produtos
public sealed record ProfitabilityItemDto(
    Guid SaleId,
    string SaleNumber,
    DateTimeOffset SaleDate,
    string CustomerName,
    string ProductName,
    string CategoryName,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalRevenue,
    decimal HistoricalCostCpv,
    decimal GrossMarginAmount,
    decimal GrossMarginPercent,
    Guid BranchId,
    string BranchName
);

public sealed record ProfitabilitySummaryDto(
    decimal TotalGrossRevenue,
    decimal TotalCpvCost,
    decimal TotalGrossMarginAmount,
    decimal OverallGrossMarginPercent,
    decimal TotalItemsSold,
    int TotalRecords
);

// DTOs auxiliares para exportadores
public record CashFlowReportItemDto(
    DateOnly Date,
    string Description,
    decimal Inflows,
    decimal Outflows,
    decimal NetFlow,
    decimal AccumulatedBalance
);
public record CashFlowReportSummaryDto(
    decimal TotalInflows,
    decimal TotalOutflows,
    decimal NetCashFlow,
    decimal FinalProjectedBalance,
    int TotalDays
);
public record DreReportLineDto(
    string Code,
    string LineName,
    decimal Amount,
    decimal PercentageOfGrossRevenue,
    bool IsTotalizer
);
public record DreReportSummaryDto(
    decimal GrossRevenue,
    decimal NetRevenue,
    decimal GrossProfit,
    decimal Ebitda,
    decimal NetProfit,
    decimal NetMarginPercentage
);
