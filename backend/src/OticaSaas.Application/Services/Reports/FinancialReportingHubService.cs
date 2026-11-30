using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Reports.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Reports;

public sealed class FinancialReportingHubService
{
    private readonly AppDbContext _context;

    public FinancialReportingHubService(AppDbContext context)
    {
        _context = context;
    }

    #region 1. Aging de Contas a Receber
    public async Task<PagedReportResultDto<AgingReceivableItemDto, AgingReceivableSummaryDto>> GetAgingReceivablesAsync(
        ReportFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var query = _context.FinancialReceivables
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Branch)
            .Where(r => r.TenantId == filter.TenantId);

        if (filter.BranchId.HasValue)
        {
            query = query.Where(r => r.BranchId == filter.BranchId.Value);
        }

        if (filter.StartDate.HasValue)
        {
            query = query.Where(r => r.DueDate >= filter.StartDate.Value);
        }

        if (filter.EndDate.HasValue)
        {
            query = query.Where(r => r.DueDate <= filter.EndDate.Value);
        }

        if (filter.CustomerId.HasValue)
        {
            query = query.Where(r => r.CustomerId == filter.CustomerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query = query.Where(r => r.Status == filter.Status);
        }
        else
        {
            query = query.Where(r => r.Status != "PAID" && r.Status != "CANCELED");
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(r => r.ReceivableNumber.ToLower().Contains(term)
                                  || r.Description.ToLower().Contains(term)
                                  || (r.Customer != null && r.Customer.Name.ToLower().Contains(term)));
        }

        var allItems = await query.Select(r => new
        {
            r.Id,
            r.ReceivableNumber,
            r.Description,
            r.CustomerId,
            CustomerName = r.Customer != null ? r.Customer.Name : "Cliente Consumidor",
            OriginalAmount = r.Amount,
            RemainingAmount = r.Amount - r.PaidAmount,
            r.DueDate,
            r.IssueDate,
            r.Status,
            r.BranchId,
            BranchName = r.Branch != null ? r.Branch.Name : "Matriz"
        }).ToListAsync(cancellationToken);

        decimal totalReceivable = 0;
        decimal totalOverdue = 0;
        decimal currentAmount = 0;
        decimal aging1To30 = 0;
        decimal aging31To60 = 0;
        decimal aging61To90 = 0;
        decimal aging90Plus = 0;

        var processedItems = new List<AgingReceivableItemDto>();

        foreach (var item in allItems)
        {
            var daysOverdue = item.DueDate < today ? today.DayNumber - item.DueDate.DayNumber : 0;
            string bucket;

            if (item.DueDate >= today)
            {
                bucket = "A Vencer";
                currentAmount += item.RemainingAmount;
            }
            else if (daysOverdue <= 30)
            {
                bucket = "1-30D";
                aging1To30 += item.RemainingAmount;
                totalOverdue += item.RemainingAmount;
            }
            else if (daysOverdue <= 60)
            {
                bucket = "31-60D";
                aging31To60 += item.RemainingAmount;
                totalOverdue += item.RemainingAmount;
            }
            else if (daysOverdue <= 90)
            {
                bucket = "61-90D";
                aging61To90 += item.RemainingAmount;
                totalOverdue += item.RemainingAmount;
            }
            else
            {
                bucket = "90D+";
                aging90Plus += item.RemainingAmount;
                totalOverdue += item.RemainingAmount;
            }

            totalReceivable += item.RemainingAmount;

            processedItems.Add(new AgingReceivableItemDto(
                item.Id,
                item.ReceivableNumber,
                item.Description,
                item.CustomerId,
                item.CustomerName,
                item.OriginalAmount,
                item.RemainingAmount,
                item.DueDate,
                item.IssueDate,
                item.Status,
                daysOverdue,
                bucket,
                item.BranchId,
                item.BranchName
            ));
        }

        var summary = new AgingReceivableSummaryDto(
            totalReceivable,
            totalOverdue,
            currentAmount,
            aging1To30,
            aging31To60,
            aging61To90,
            aging90Plus,
            processedItems.Count
        );

        int totalRecords = processedItems.Count;
        int pageSize = filter.PageSize > 0 ? filter.PageSize : 50;
        int pageNumber = filter.PageNumber > 0 ? filter.PageNumber : 1;
        int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);

        var pagedItems = processedItems
            .OrderByDescending(x => x.DaysOverdue)
            .ThenBy(x => x.DueDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedReportResultDto<AgingReceivableItemDto, AgingReceivableSummaryDto>(
            pageNumber,
            pageSize,
            totalRecords,
            totalPages,
            summary,
            pagedItems
        );
    }
    #endregion

    #region 2. Aging de Contas a Pagar
    public async Task<PagedReportResultDto<AgingPayableItemDto, AgingPayableSummaryDto>> GetAgingPayablesAsync(
        ReportFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var query = _context.FinancialPayables
            .AsNoTracking()
            .Include(p => p.Supplier)
            .Include(p => p.Branch)
            .Where(p => p.TenantId == filter.TenantId);

        if (filter.BranchId.HasValue)
        {
            query = query.Where(p => p.BranchId == filter.BranchId.Value);
        }

        if (filter.StartDate.HasValue)
        {
            query = query.Where(p => p.DueDate >= filter.StartDate.Value);
        }

        if (filter.EndDate.HasValue)
        {
            query = query.Where(p => p.DueDate <= filter.EndDate.Value);
        }

        if (filter.SupplierId.HasValue)
        {
            query = query.Where(p => p.SupplierId == filter.SupplierId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query = query.Where(p => p.Status == filter.Status);
        }
        else
        {
            query = query.Where(p => p.Status != "PAID" && p.Status != "CANCELED");
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(p => p.PayableNumber.ToLower().Contains(term)
                                  || p.Description.ToLower().Contains(term)
                                  || (p.Supplier != null && p.Supplier.Name.ToLower().Contains(term)));
        }

        var allItems = await query.Select(p => new
        {
            p.Id,
            p.PayableNumber,
            p.Description,
            p.SupplierId,
            SupplierName = p.Supplier != null ? p.Supplier.Name : "Fornecedor Diversos",
            OriginalAmount = p.Amount,
            RemainingAmount = p.Amount - p.PaidAmount,
            p.DueDate,
            p.IssueDate,
            p.Status,
            p.BranchId,
            BranchName = p.Branch != null ? p.Branch.Name : "Matriz"
        }).ToListAsync(cancellationToken);

        decimal totalPayable = 0;
        decimal totalOverdue = 0;
        decimal currentAmount = 0;
        decimal aging1To30 = 0;
        decimal aging31To60 = 0;
        decimal aging61To90 = 0;
        decimal aging90Plus = 0;

        var processedItems = new List<AgingPayableItemDto>();

        foreach (var item in allItems)
        {
            var daysOverdue = item.DueDate < today ? today.DayNumber - item.DueDate.DayNumber : 0;
            string bucket;

            if (item.DueDate >= today)
            {
                bucket = "A Vencer";
                currentAmount += item.RemainingAmount;
            }
            else if (daysOverdue <= 30)
            {
                bucket = "1-30D";
                aging1To30 += item.RemainingAmount;
                totalOverdue += item.RemainingAmount;
            }
            else if (daysOverdue <= 60)
            {
                bucket = "31-60D";
                aging31To60 += item.RemainingAmount;
                totalOverdue += item.RemainingAmount;
            }
            else if (daysOverdue <= 90)
            {
                bucket = "61-90D";
                aging61To90 += item.RemainingAmount;
                totalOverdue += item.RemainingAmount;
            }
            else
            {
                bucket = "90D+";
                aging90Plus += item.RemainingAmount;
                totalOverdue += item.RemainingAmount;
            }

            totalPayable += item.RemainingAmount;

            processedItems.Add(new AgingPayableItemDto(
                item.Id,
                item.PayableNumber,
                item.Description,
                item.SupplierId,
                item.SupplierName,
                item.OriginalAmount,
                item.RemainingAmount,
                item.DueDate,
                item.IssueDate,
                item.Status,
                daysOverdue,
                bucket,
                item.BranchId,
                item.BranchName
            ));
        }

        var summary = new AgingPayableSummaryDto(
            totalPayable,
            totalOverdue,
            currentAmount,
            aging1To30,
            aging31To60,
            aging61To90,
            aging90Plus,
            0m,
            processedItems.Count
        );

        int totalRecords = processedItems.Count;
        int pageSize = filter.PageSize > 0 ? filter.PageSize : 50;
        int pageNumber = filter.PageNumber > 0 ? filter.PageNumber : 1;
        int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);

        var pagedItems = processedItems
            .OrderByDescending(x => x.DaysOverdue)
            .ThenBy(x => x.DueDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedReportResultDto<AgingPayableItemDto, AgingPayableSummaryDto>(
            pageNumber,
            pageSize,
            totalRecords,
            totalPages,
            summary,
            pagedItems
        );
    }
    #endregion

    #region 3. Extrato Financeiro Consolidado
    public async Task<PagedReportResultDto<ConsolidatedStatementItemDto, ConsolidatedStatementSummaryDto>> GetConsolidatedStatementAsync(
        ReportFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var query = _context.CashMovements
            .AsNoTracking()
            .Where(m => m.TenantId == filter.TenantId);

        if (filter.BranchId.HasValue)
        {
            query = query.Where(m => m.BranchId == filter.BranchId.Value);
        }

        if (filter.StartDate.HasValue)
        {
            var startDto = new DateTimeOffset(filter.StartDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            query = query.Where(m => m.CreatedAt >= startDto);
        }

        if (filter.EndDate.HasValue)
        {
            var endDto = new DateTimeOffset(filter.EndDate.Value.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);
            query = query.Where(m => m.CreatedAt <= endDto);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(m => (m.Description != null && m.Description.ToLower().Contains(term))
                                  || m.Category.ToLower().Contains(term));
        }

        var allMovements = await query
            .OrderBy(m => m.CreatedAt)
            .Select(m => new ConsolidatedStatementItemDto(
                m.Id,
                m.CreatedAt,
                m.Description ?? m.Category,
                m.Type,
                m.Category,
                m.Amount,
                m.CashSessionId,
                "Caixa Operacional",
                m.PaymentMethod ?? "Manual",
                m.BranchId,
                "Matriz"
            ))
            .ToListAsync(cancellationToken);

        decimal totalInflows = allMovements.Where(x => x.Type.Equals("in", StringComparison.OrdinalIgnoreCase) || x.Type.Equals("INFLOW", StringComparison.OrdinalIgnoreCase) || x.Type.Equals("ENTRADA", StringComparison.OrdinalIgnoreCase)).Sum(x => x.Amount);
        decimal totalOutflows = allMovements.Where(x => x.Type.Equals("out", StringComparison.OrdinalIgnoreCase) || x.Type.Equals("OUTFLOW", StringComparison.OrdinalIgnoreCase) || x.Type.Equals("SAIDA", StringComparison.OrdinalIgnoreCase)).Sum(x => x.Amount);
        decimal netCashFlow = totalInflows - totalOutflows;

        var summary = new ConsolidatedStatementSummaryDto(
            totalInflows,
            totalOutflows,
            netCashFlow,
            0m,
            netCashFlow,
            allMovements.Count
        );

        int totalRecords = allMovements.Count;
        int pageSize = filter.PageSize > 0 ? filter.PageSize : 50;
        int pageNumber = filter.PageNumber > 0 ? filter.PageNumber : 1;
        int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);

        var pagedItems = allMovements
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedReportResultDto<ConsolidatedStatementItemDto, ConsolidatedStatementSummaryDto>(
            pageNumber,
            pageSize,
            totalRecords,
            totalPages,
            summary,
            pagedItems
        );
    }
    #endregion

    #region 4. Divergências de Conciliação
    public async Task<PagedReportResultDto<ReconciliationDivergenceItemDto, ReconciliationDivergenceSummaryDto>> GetReconciliationDivergencesAsync(
        ReportFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // 1. Itens Bancários Pendentes
        var bankQuery = _context.BankStatementItems
            .AsNoTracking()
            .Include(b => b.Import)
            .Where(b => b.TenantId == filter.TenantId && b.Status == BankStatementItemStatus.PENDING);

        if (filter.BranchId.HasValue)
        {
            bankQuery = bankQuery.Where(b => b.BranchId == filter.BranchId.Value);
        }

        if (filter.StartDate.HasValue)
        {
            bankQuery = bankQuery.Where(b => b.TxDate >= filter.StartDate.Value);
        }

        if (filter.EndDate.HasValue)
        {
            bankQuery = bankQuery.Where(b => b.TxDate <= filter.EndDate.Value);
        }

        var bankItems = await bankQuery.ToListAsync(cancellationToken);

        // 2. Expectativas de Adquirentes com Divergência de Taxa / Pendentes
        var cardQuery = _context.CardSettlementsExpected
            .AsNoTracking()
            .Where(c => c.TenantId == filter.TenantId);

        if (filter.BranchId.HasValue)
        {
            cardQuery = cardQuery.Where(c => c.BranchId == filter.BranchId.Value);
        }

        if (filter.StartDate.HasValue)
        {
            cardQuery = cardQuery.Where(c => c.ExpectedDueDate >= filter.StartDate.Value);
        }

        if (filter.EndDate.HasValue)
        {
            cardQuery = cardQuery.Where(c => c.ExpectedDueDate <= filter.EndDate.Value);
        }

        var cardItems = await cardQuery.ToListAsync(cancellationToken);

        var list = new List<ReconciliationDivergenceItemDto>();

        foreach (var b in bankItems)
        {
            var daysPending = today.DayNumber - b.TxDate.DayNumber;
            var desc = !string.IsNullOrWhiteSpace(b.Memo) ? b.Memo : (b.PayeeName ?? "Item Bancário Pendente");
            list.Add(new ReconciliationDivergenceItemDto(
                b.Id,
                "BANK",
                b.TxDate,
                desc,
                b.Amount,
                0m,
                b.Amount,
                "UNMATCHED_ITEM",
                daysPending > 0 ? daysPending : 0,
                "PENDING",
                b.BranchId,
                "Matriz"
            ));
        }

        foreach (var c in cardItems)
        {
            var statusStr = c.Status.ToString();
            var isPending = statusStr == "EXPECTED" || statusStr == "PENDING";
            var hasFeeDiff = Math.Abs(c.ExpectedMdrAmount - c.SettledNetAmount) > 0.01m && c.SettledNetAmount > 0;

            if (isPending || hasFeeDiff)
            {
                var daysPending = today.DayNumber - c.ExpectedDueDate.DayNumber;
                var actual = c.SettledNetAmount;
                var disc = Math.Abs(c.ExpectedMdrAmount - actual);
                var type = hasFeeDiff ? "MDR_MISMATCH" : "UNMATCHED_ITEM";

                list.Add(new ReconciliationDivergenceItemDto(
                    c.Id,
                    "ACQUIRER",
                    c.ExpectedDueDate,
                    $"Adquirente {c.AcquirerName} - NSU {c.Nsu}",
                    c.ExpectedMdrAmount,
                    actual,
                    disc,
                    type,
                    daysPending > 0 ? daysPending : 0,
                    statusStr,
                    c.BranchId,
                    "Matriz"
                ));
            }
        }

        int totalBank = bankItems.Count;
        int totalAcquirer = cardItems.Count(c => c.Status.ToString() == "EXPECTED" || c.Status.ToString() == "PENDING");
        decimal mdrDiffTotal = list.Where(x => x.DiscrepancyType == "MDR_MISMATCH").Sum(x => x.DiscrepancyAmount);
        decimal pendingTotal = list.Sum(x => x.DiscrepancyAmount);

        var summary = new ReconciliationDivergenceSummaryDto(
            totalBank,
            totalAcquirer,
            mdrDiffTotal,
            pendingTotal,
            list.Count
        );

        int totalRecords = list.Count;
        int pageSize = filter.PageSize > 0 ? filter.PageSize : 50;
        int pageNumber = filter.PageNumber > 0 ? filter.PageNumber : 1;
        int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);

        var pagedItems = list
            .OrderByDescending(x => x.DaysPending)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedReportResultDto<ReconciliationDivergenceItemDto, ReconciliationDivergenceSummaryDto>(
            pageNumber,
            pageSize,
            totalRecords,
            totalPages,
            summary,
            pagedItems
        );
    }
    #endregion

    #region 5. Produção Comercial & Comissões
    public async Task<PagedReportResultDto<CommercialProductivityItemDto, CommercialProductivitySummaryDto>> GetCommercialProductivityAsync(
        ReportFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var salesQuery = _context.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Where(s => s.TenantId == filter.TenantId && s.SellerUserId != null && (s.Status == "COMPLETED" || s.Status == "completed" || s.Status == "SOLD" || s.Status == "sold"));

        if (filter.BranchId.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.BranchId == filter.BranchId.Value);
        }

        if (filter.StartDate.HasValue)
        {
            var startDto = new DateTimeOffset(filter.StartDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            salesQuery = salesQuery.Where(s => s.SoldAt >= startDto);
        }

        if (filter.EndDate.HasValue)
        {
            var endDto = new DateTimeOffset(filter.EndDate.Value.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);
            salesQuery = salesQuery.Where(s => s.SoldAt <= endDto);
        }

        if (filter.SellerId.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.SellerUserId == filter.SellerId.Value);
        }

        var salesList = await salesQuery.ToListAsync(cancellationToken);

        var groupedBySeller = salesList
            .GroupBy(s => s.SellerUserId)
            .Select(g => new
            {
                SellerId = g.Key,
                SalesCount = g.Count(),
                TotalAmount = g.Sum(s => s.TotalAmount),
                BranchId = g.First().BranchId,
                BranchName = g.First().Branch != null ? g.First().Branch.Name : "Matriz"
            }).ToList();

        var sellerGuids = groupedBySeller.Where(g => g.SellerId.HasValue).Select(g => g.SellerId!.Value).Distinct().ToList();
        var sellers = await _context.Users
            .AsNoTracking()
            .Where(u => u.TenantId==filter.TenantId && sellerGuids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Name ?? u.Email, cancellationToken);

        var commissions = await _context.CommissionEntries
            .AsNoTracking()
            .Where(c => c.TenantId == filter.TenantId && sellerGuids.Contains(c.SellerId))
            .GroupBy(c => c.SellerId)
            .Select(g => new { SellerId = g.Key, TotalCommission = g.Sum(c => c.NetCommissionAmount) })
            .ToDictionaryAsync(x => x.SellerId, x => x.TotalCommission, cancellationToken);

        var goalQuery=_context.SalesGoals.AsNoTracking().Where(g=>g.TenantId==filter.TenantId && g.SellerId.HasValue && sellerGuids.Contains(g.SellerId.Value) && g.DeletedAt==null && g.Status!="CANCELED");
        if(filter.BranchId.HasValue) goalQuery=goalQuery.Where(g=>g.BranchId==filter.BranchId.Value);
        var monthStart=filter.StartDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var monthEnd=filter.EndDate ?? monthStart;
        var periods=new List<string>();
        for(var month=new DateOnly(monthStart.Year,monthStart.Month,1);month<=monthEnd;month=month.AddMonths(1)) {periods.Add($"{month.Year:D4}-{month.Month:D2}");if(periods.Count>=120)break;}
        var goals=await goalQuery.Where(g=>periods.Contains(g.CompetencyPeriod)).GroupBy(g=>g.SellerId!.Value).Select(g=>new{SellerId=g.Key,Target=g.Sum(x=>x.TargetAmount)}).ToDictionaryAsync(g=>g.SellerId,g=>g.Target,cancellationToken);
        var list = new List<CommercialProductivityItemDto>();

        foreach (var g in groupedBySeller)
        {
            var sellerId = g.SellerId ?? Guid.Empty;
            var sellerName = sellers.TryGetValue(sellerId, out var name) ? name : "Vendedor Indefinido";
            var avgTicket = g.SalesCount > 0 ? g.TotalAmount / g.SalesCount : 0m;
            var comm = commissions.TryGetValue(sellerId, out var cVal) ? cVal : 0m;
            var target=goals.TryGetValue(sellerId,out var configuredTarget)?configuredTarget:0m;

            list.Add(new CommercialProductivityItemDto(
                sellerId,
                sellerName,
                g.SalesCount,
                g.TotalAmount,
                avgTicket,
                target,
                target > 0 ? (g.TotalAmount / target) * 100m : 0m,
                comm,
                target>0 ? "CALCULATED" : "NO_GOAL",
                g.BranchId,
                g.BranchName
            ));
        }

        decimal totalSalesAmount = list.Sum(x => x.TotalSalesAmount);
        decimal totalCommissionAmount = list.Sum(x => x.CommissionAmount);
        int totalSalesCount = list.Sum(x => x.TotalSalesCount);
        decimal overallAvgTicket = totalSalesCount > 0 ? totalSalesAmount / totalSalesCount : 0m;

        var summary = new CommercialProductivitySummaryDto(
            totalSalesAmount,
            totalCommissionAmount,
            totalSalesCount,
            overallAvgTicket,
            list.Count > 0 ? list.Average(x => x.GoalAchievementPercent) : 0m,
            list.Count
        );

        int totalRecords = list.Count;
        int pageSize = filter.PageSize > 0 ? filter.PageSize : 50;
        int pageNumber = filter.PageNumber > 0 ? filter.PageNumber : 1;
        int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);

        var pagedItems = list
            .OrderByDescending(x => x.TotalSalesAmount)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedReportResultDto<CommercialProductivityItemDto, CommercialProductivitySummaryDto>(
            pageNumber,
            pageSize,
            totalRecords,
            totalPages,
            summary,
            pagedItems
        );
    }
    #endregion

    #region 6. Rentabilidade de Vendas & Produtos
    public async Task<PagedReportResultDto<ProfitabilityItemDto, ProfitabilitySummaryDto>> GetProfitabilityAsync(
        ReportFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var itemsQuery = _context.SaleItems
            .AsNoTracking()
            .Include(si => si.Sale)
                .ThenInclude(s => s!.Customer)
            .Include(si => si.Sale)
                .ThenInclude(s => s!.Branch)
            .Include(si => si.Product)
                .ThenInclude(p => p!.Category)
            .Where(si => si.Sale != null && si.Sale.TenantId == filter.TenantId && (si.Sale.Status == "COMPLETED" || si.Sale.Status == "completed" || si.Sale.Status == "SOLD" || si.Sale.Status == "sold"));

        if (filter.BranchId.HasValue)
        {
            itemsQuery = itemsQuery.Where(si => si.Sale!.BranchId == filter.BranchId.Value);
        }

        if (filter.StartDate.HasValue)
        {
            var startDto = new DateTimeOffset(filter.StartDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            itemsQuery = itemsQuery.Where(si => si.Sale!.SoldAt >= startDto);
        }

        if (filter.EndDate.HasValue)
        {
            var endDto = new DateTimeOffset(filter.EndDate.Value.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);
            itemsQuery = itemsQuery.Where(si => si.Sale!.SoldAt <= endDto);
        }

        if (filter.CategoryId.HasValue)
        {
            itemsQuery = itemsQuery.Where(si => si.Product != null && si.Product.CategoryId == filter.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            itemsQuery = itemsQuery.Where(si => si.Description.ToLower().Contains(term)
                                             || (si.Sale != null && si.Sale.SaleNumber.ToLower().Contains(term)));
        }

        var saleItems = await itemsQuery.ToListAsync(cancellationToken);

        var saleIds = saleItems.Select(si => si.SaleId).Distinct().ToList();
        var stockMovements = await _context.StockMovements
            .AsNoTracking()
            .Where(sm => sm.TenantId == filter.TenantId
                      && sm.MovementType == "OUT"
                      && sm.ReferenceType == "SALE"
                      && sm.ReferenceId.HasValue
                      && saleIds.Contains(sm.ReferenceId.Value))
            .ToListAsync(cancellationToken);

        var cpvMap = stockMovements
            .GroupBy(sm => (sm.ReferenceId!.Value, sm.ProductId))
            .ToDictionary(g => g.Key, g => g.Sum(sm => Math.Abs(sm.PhysicalDelta) * (sm.Product != null && sm.Product.Cost.HasValue ? sm.Product.Cost.Value : 0m)));

        var list = new List<ProfitabilityItemDto>();

        foreach (var item in saleItems)
        {
            var productId = item.ProductId ?? Guid.Empty;
            var key = (item.SaleId, productId);
            decimal historicalCpv = cpvMap.TryGetValue(key, out var cost) && cost > 0 ? cost : (item.Product?.Cost ?? 0m) * item.Quantity;

            decimal totalRevenue = item.LineTotal > 0 ? item.LineTotal : (item.Quantity * item.UnitPrice);
            decimal grossMarginAmount = totalRevenue - historicalCpv;
            decimal grossMarginPercent = totalRevenue > 0 ? (grossMarginAmount / totalRevenue) * 100m : 0m;
            string productName = !string.IsNullOrWhiteSpace(item.Description) ? item.Description : (item.Product?.Name ?? "Produto");

            list.Add(new ProfitabilityItemDto(
                item.SaleId,
                item.Sale?.SaleNumber ?? "VND-000",
                item.Sale?.SoldAt ?? DateTimeOffset.UtcNow,
                item.Sale?.Customer?.Name ?? "Cliente Consumidor",
                productName,
                item.Product?.Category?.Name ?? "Geral",
                item.Quantity,
                item.UnitPrice,
                totalRevenue,
                historicalCpv,
                grossMarginAmount,
                grossMarginPercent,
                item.Sale?.BranchId ?? Guid.Empty,
                item.Sale?.Branch?.Name ?? "Matriz"
            ));
        }

        decimal totalRevenueAll = list.Sum(x => x.TotalRevenue);
        decimal totalCpvAll = list.Sum(x => x.HistoricalCostCpv);
        decimal totalMarginAll = totalRevenueAll - totalCpvAll;
        decimal overallMarginPct = totalRevenueAll > 0 ? (totalMarginAll / totalRevenueAll) * 100m : 0m;
        decimal totalQtyAll = list.Sum(x => x.Quantity);

        var summary = new ProfitabilitySummaryDto(
            totalRevenueAll,
            totalCpvAll,
            totalMarginAll,
            overallMarginPct,
            totalQtyAll,
            list.Count
        );

        int totalRecords = list.Count;
        int pageSize = filter.PageSize > 0 ? filter.PageSize : 50;
        int pageNumber = filter.PageNumber > 0 ? filter.PageNumber : 1;
        int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);

        var pagedItems = list
            .OrderByDescending(x => x.GrossMarginAmount)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedReportResultDto<ProfitabilityItemDto, ProfitabilitySummaryDto>(
            pageNumber,
            pageSize,
            totalRecords,
            totalPages,
            summary,
            pagedItems
        );
    }
    #endregion
}
