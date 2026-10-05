using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Financial;

public record CashFlowFilter(
    Guid TenantId,
    Guid BranchId,
    DateOnly StartDate,
    DateOnly EndDate,
    Guid? AccountId = null,
    string? Category = null,
    string? MovementType = null,
    int Page = 1,
    int PageSize = 20
);

public record CashFlowConsolidatedSummaryDto(
    decimal InitialOpeningBalance,
    decimal RealizedInflows,
    decimal RealizedOutflows,
    decimal NetRealized,
    decimal CurrentBalance,
    decimal ProjectedInflows,
    decimal ProjectedOutflows,
    decimal NetProjected,
    decimal ProjectedClosingBalance,
    decimal OverdueReceivablesAmount,
    decimal OverduePayablesAmount
);

public record CashFlowDayPointDto(
    string Date,
    decimal OpeningBalance,
    decimal RealizedInflow,
    decimal RealizedOutflow,
    decimal RealizedNet,
    decimal RealizedClosingBalance,
    decimal ProjectedInflow,
    decimal ProjectedOutflow,
    decimal ProjectedNet,
    decimal ProjectedClosingBalance
);

public record CashFlowMovementItemDto(
    Guid Id,
    DateTimeOffset CreatedAt,
    string DateFormatted,
    string Description,
    string Category,
    string MovementType, // "in" ou "out"
    decimal Amount,
    string? PaymentMethod,
    string? CashLabel,
    string SourceType, // RECEIVABLE_PAYMENT, PAYABLE_PAYMENT, RECEIVABLE_REVERSAL, PAYABLE_REVERSAL, TRANSFER, CASH_SUPPLY, CASH_WITHDRAWAL, SALE, MANUAL_ADJUSTMENT
    Guid? SourceId,
    string? SourceNumber,
    Guid? CustomerOrSupplierId,
    string? CustomerOrSupplierName
);

public record CashFlowAccountSummaryDto(
    string AccountId,
    string Name,
    string Type, // "CASH", "BANK"
    Guid BranchId,
    decimal CurrentBalance,
    decimal InflowsPeriod,
    decimal OutflowsPeriod,
    decimal ProjectedBalance,
    bool IsActive
);

public record CashFlowConsolidatedResultDto(
    CashFlowConsolidatedSummaryDto Summary,
    List<CashFlowDayPointDto> TimeSeries,
    List<CashFlowAccountSummaryDto> Accounts
);

public record CashFlowMovementsPagedResultDto(
    List<CashFlowMovementItemDto> Items,
    int TotalCount,
    int Page,
    int PageSize
);

public class CashFlowConsolidatedService
{
    private readonly AppDbContext _dbContext;

    public CashFlowConsolidatedService(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<CashFlowConsolidatedResultDto> GetConsolidatedAsync(CashFlowFilter filter, CancellationToken cancellationToken = default)
    {
        var startDateTime = new DateTimeOffset(filter.StartDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var endDateTime = new DateTimeOffset(filter.EndDate.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);

        // 1. Saldo Inicial Histórico antes de StartDate
        var priorMovements = await _dbContext.CashMovements
            .AsNoTracking()
            .Where(m => m.TenantId == filter.TenantId 
                     && m.BranchId == filter.BranchId
                     && m.CreatedAt < startDateTime)
            .ToListAsync(cancellationToken);

        decimal priorInflows = priorMovements.Where(m => m.Type.Equals("in", StringComparison.OrdinalIgnoreCase)).Sum(m => Math.Abs(m.Amount));
        decimal priorOutflows = priorMovements.Where(m => m.Type.Equals("out", StringComparison.OrdinalIgnoreCase)).Sum(m => Math.Abs(m.Amount));
        decimal initialOpeningBalance = priorInflows - priorOutflows;

        // 2. Movimentos Realizados no Período [StartDate, EndDate]
        var periodMovements = await _dbContext.CashMovements
            .AsNoTracking()
            .Where(m => m.TenantId == filter.TenantId
                     && m.BranchId == filter.BranchId
                     && m.CreatedAt >= startDateTime
                     && m.CreatedAt <= endDateTime)
            .ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            periodMovements = periodMovements.Where(m => m.Category.Equals(filter.Category, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        decimal realizedInflows = periodMovements
            .Where(m => m.Type.Equals("in", StringComparison.OrdinalIgnoreCase))
            .Sum(m => Math.Abs(m.Amount));

        decimal realizedOutflows = periodMovements
            .Where(m => m.Type.Equals("out", StringComparison.OrdinalIgnoreCase))
            .Sum(m => Math.Abs(m.Amount));

        decimal netRealized = realizedInflows - realizedOutflows;
        decimal currentBalance = initialOpeningBalance + netRealized;

        // 3. Projeção no Horizonte (Recebíveis e Payables com status OPEN/PARTIALLY_PAID)
        // Regra do Saldo Remanescente (RemainingAmount oficial)
        var openReceivables = await _dbContext.FinancialReceivables
            .AsNoTracking()
            .Where(r => r.BranchId == filter.BranchId
                     && r.DeletedAt == null
                     && (r.Status.ToUpper() == "OPEN" || r.Status.ToUpper() == "PARTIALLY_PAID"))
            .ToListAsync(cancellationToken);

        var openPayables = await _dbContext.FinancialPayables
            .AsNoTracking()
            .Where(p => p.BranchId == filter.BranchId
                     && p.DeletedAt == null
                     && (p.Status.ToUpper() == "OPEN" || p.Status.ToUpper() == "PARTIALLY_PAID"))
            .ToListAsync(cancellationToken);

        // Vencidos antes de StartDate (classificados e alocados no primeiro dia do horizonte)
        decimal overdueReceivables = openReceivables
            .Where(r => r.DueDate < filter.StartDate && r.RemainingAmount > 0)
            .Sum(r => r.RemainingAmount);

        decimal overduePayables = openPayables
            .Where(p => p.DueDate < filter.StartDate && p.RemainingAmount > 0)
            .Sum(p => p.RemainingAmount);

        // Projeção dentro da janela [StartDate, EndDate]
        decimal periodProjectedInflows = openReceivables
            .Where(r => r.DueDate >= filter.StartDate && r.DueDate <= filter.EndDate && r.RemainingAmount > 0)
            .Sum(r => r.RemainingAmount) + overdueReceivables;

        decimal periodProjectedOutflows = openPayables
            .Where(p => p.DueDate >= filter.StartDate && p.DueDate <= filter.EndDate && p.RemainingAmount > 0)
            .Sum(p => p.RemainingAmount) + overduePayables;

        decimal netProjected = periodProjectedInflows - periodProjectedOutflows;
        decimal projectedClosingBalance = currentBalance + netProjected;

        var summary = new CashFlowConsolidatedSummaryDto(
            InitialOpeningBalance: initialOpeningBalance,
            RealizedInflows: realizedInflows,
            RealizedOutflows: realizedOutflows,
            NetRealized: netRealized,
            CurrentBalance: currentBalance,
            ProjectedInflows: periodProjectedInflows,
            ProjectedOutflows: periodProjectedOutflows,
            NetProjected: netProjected,
            ProjectedClosingBalance: projectedClosingBalance,
            OverdueReceivablesAmount: overdueReceivables,
            OverduePayablesAmount: overduePayables
        );

        // 4. Construção da Série Temporal Dia a Dia
        var timeSeries = new List<CashFlowDayPointDto>();
        decimal runningRealizedBalance = initialOpeningBalance;
        decimal runningProjectedBalance = initialOpeningBalance;

        var realizedInByDate = periodMovements
            .Where(m => m.Type.Equals("in", StringComparison.OrdinalIgnoreCase))
            .GroupBy(m => DateOnly.FromDateTime(m.CreatedAt.DateTime))
            .ToDictionary(g => g.Key, g => g.Sum(m => Math.Abs(m.Amount)));

        var realizedOutByDate = periodMovements
            .Where(m => m.Type.Equals("out", StringComparison.OrdinalIgnoreCase))
            .GroupBy(m => DateOnly.FromDateTime(m.CreatedAt.DateTime))
            .ToDictionary(g => g.Key, g => g.Sum(m => Math.Abs(m.Amount)));

        var projectedInByDate = openReceivables
            .Where(r => r.DueDate >= filter.StartDate && r.DueDate <= filter.EndDate && r.RemainingAmount > 0)
            .GroupBy(r => r.DueDate)
            .ToDictionary(g => g.Key, g => g.Sum(r => r.RemainingAmount));

        var projectedOutByDate = openPayables
            .Where(p => p.DueDate >= filter.StartDate && p.DueDate <= filter.EndDate && p.RemainingAmount > 0)
            .GroupBy(p => p.DueDate)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.RemainingAmount));

        var currDate = filter.StartDate;
        while (currDate <= filter.EndDate)
        {
            decimal dayRealIn = realizedInByDate.GetValueOrDefault(currDate, 0m);
            decimal dayRealOut = realizedOutByDate.GetValueOrDefault(currDate, 0m);
            decimal dayRealNet = dayRealIn - dayRealOut;

            decimal dayOpening = runningRealizedBalance;
            runningRealizedBalance += dayRealNet;

            decimal dayProjIn = projectedInByDate.GetValueOrDefault(currDate, 0m);
            if (currDate == filter.StartDate)
            {
                dayProjIn += overdueReceivables;
            }

            decimal dayProjOut = projectedOutByDate.GetValueOrDefault(currDate, 0m);
            if (currDate == filter.StartDate)
            {
                dayProjOut += overduePayables;
            }

            decimal dayProjNet = dayProjIn - dayProjOut;
            runningProjectedBalance += dayRealNet + dayProjNet;

            timeSeries.Add(new CashFlowDayPointDto(
                Date: currDate.ToString("yyyy-MM-dd"),
                OpeningBalance: dayOpening,
                RealizedInflow: dayRealIn,
                RealizedOutflow: dayRealOut,
                RealizedNet: dayRealNet,
                RealizedClosingBalance: runningRealizedBalance,
                ProjectedInflow: dayProjIn,
                ProjectedOutflow: dayProjOut,
                ProjectedNet: dayProjNet,
                ProjectedClosingBalance: runningProjectedBalance
            ));

            currDate = currDate.AddDays(1);
        }

        // 5. Visão por Conta Financeira
        var accounts = await GetAccountsSummaryInternalAsync(filter, cancellationToken);

        return new CashFlowConsolidatedResultDto(summary, timeSeries, accounts);
    }

    public async Task<CashFlowMovementsPagedResultDto> GetMovementsAsync(CashFlowFilter filter, CancellationToken cancellationToken = default)
    {
        var startDateTime = new DateTimeOffset(filter.StartDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var endDateTime = new DateTimeOffset(filter.EndDate.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);

        var query = _dbContext.CashMovements
            .AsNoTracking()
            .Include(m => m.CashSession)
            .Where(m => m.TenantId == filter.TenantId 
                     && m.BranchId == filter.BranchId
                     && m.CreatedAt >= startDateTime 
                     && m.CreatedAt <= endDateTime);

        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            query = query.Where(m => m.Category == filter.Category);
        }

        if (!string.IsNullOrWhiteSpace(filter.MovementType))
        {
            query = query.Where(m => m.Type == filter.MovementType);
        }

        int totalCount = await query.CountAsync(cancellationToken);
        int page = filter.Page < 1 ? 1 : filter.Page;
        int pageSize = filter.PageSize < 1 ? 20 : (filter.PageSize > 100 ? 100 : filter.PageSize);

        var rawItems = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = new List<CashFlowMovementItemDto>();
        foreach (var m in rawItems)
        {
            string sourceType = "MANUAL_ADJUSTMENT";
            string? sourceNumber = null;
            Guid? sourceId = m.CorrelationId;
            Guid? entityId = null;
            string? entityName = null;

            if (m.Category.Equals("sale", StringComparison.OrdinalIgnoreCase) || m.Description?.Contains("Recebimento", StringComparison.OrdinalIgnoreCase) == true)
            {
                sourceType = m.Description?.Contains("Estorno", StringComparison.OrdinalIgnoreCase) == true ? "RECEIVABLE_REVERSAL" : "RECEIVABLE_PAYMENT";
            }
            else if (m.Category.Equals("payable", StringComparison.OrdinalIgnoreCase) || m.Description?.Contains("conta a pagar", StringComparison.OrdinalIgnoreCase) == true)
            {
                sourceType = m.Description?.Contains("Estorno", StringComparison.OrdinalIgnoreCase) == true ? "PAYABLE_REVERSAL" : "PAYABLE_PAYMENT";
            }
            else if (m.Category.Equals("transfer", StringComparison.OrdinalIgnoreCase))
            {
                sourceType = "TRANSFER";
            }
            else if (m.Category.Equals("cash", StringComparison.OrdinalIgnoreCase))
            {
                sourceType = m.Type == "in" ? "CASH_SUPPLY" : "CASH_WITHDRAWAL";
            }

            items.Add(new CashFlowMovementItemDto(
                Id: m.Id,
                CreatedAt: m.CreatedAt,
                DateFormatted: m.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                Description: m.Description ?? "Movimentação Financeira",
                Category: m.Category,
                MovementType: m.Type,
                Amount: Math.Abs(m.Amount),
                PaymentMethod: m.PaymentMethod ?? "Outros",
                CashLabel: m.CashSession?.CashLabel ?? "Caixa Principal",
                SourceType: sourceType,
                SourceId: sourceId,
                SourceNumber: sourceNumber,
                CustomerOrSupplierId: entityId,
                CustomerOrSupplierName: entityName
            ));
        }

        return new CashFlowMovementsPagedResultDto(items, totalCount, page, pageSize);
    }

    private async Task<List<CashFlowAccountSummaryDto>> GetAccountsSummaryInternalAsync(CashFlowFilter filter, CancellationToken cancellationToken)
    {
        var result = new List<CashFlowAccountSummaryDto>();

        var cashMovements = await _dbContext.CashMovements
            .AsNoTracking()
            .Where(m => m.TenantId == filter.TenantId && m.BranchId == filter.BranchId)
            .ToListAsync(cancellationToken);

        decimal cashInflows = cashMovements.Where(m => m.Type == "in").Sum(m => Math.Abs(m.Amount));
        decimal cashOutflows = cashMovements.Where(m => m.Type == "out").Sum(m => Math.Abs(m.Amount));
        decimal currentCashBalance = cashInflows - cashOutflows;

        result.Add(new CashFlowAccountSummaryDto(
            AccountId: "caixa-principal",
            Name: "Caixa Operacional (Loja)",
            Type: "CASH",
            BranchId: filter.BranchId,
            CurrentBalance: currentCashBalance,
            InflowsPeriod: cashInflows,
            OutflowsPeriod: cashOutflows,
            ProjectedBalance: currentCashBalance,
            IsActive: true
        ));

        result.Add(new CashFlowAccountSummaryDto(
            AccountId: "banco-principal",
            Name: "Conta Bancária Principal",
            Type: "BANK",
            BranchId: filter.BranchId,
            CurrentBalance: 0m,
            InflowsPeriod: 0m,
            OutflowsPeriod: 0m,
            ProjectedBalance: 0m,
            IsActive: true
        ));

        return result;
    }
}
