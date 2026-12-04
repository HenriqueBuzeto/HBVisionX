using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IPermissionEngine _permissionEngine;
    private readonly BranchScopeResolver _branchScopeResolver;

    public DashboardController(
        AppDbContext dbContext,
        IPermissionEngine permissionEngine,
        BranchScopeResolver branchScopeResolver)
    {
        _dbContext = dbContext;
        _permissionEngine = permissionEngine;
        _branchScopeResolver = branchScopeResolver;
    }

    private async Task<bool> HasPermissionAsync(Guid tenantId, Guid userId, string permissionKey, CancellationToken cancellationToken)
    {
        var decision = await _permissionEngine.EvaluateAsync(tenantId, userId, permissionKey, EnforcementMode.Enforced, cancellationToken);
        return decision.Allowed;
    }

    [HttpGet("summary")]
    [RequirePermission(Permissions.Dashboard.View)]
    public async Task<ActionResult<object>> Summary(
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // Resolução do escopo de filial
        var branchScope = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);
        Guid? effectiveBranchId = branchId;
        if (branchScope.Mode == BranchScopeMode.Local && branchScope.LocalBranchId.HasValue)
        {
            effectiveBranchId = branchScope.LocalBranchId.Value;
        }
        else if (branchScope.Mode == BranchScopeMode.Group && effectiveBranchId.HasValue && !branchScope.AllowedBranchIds.Contains(effectiveBranchId.Value))
        {
            return Forbid();
        }

        // Avaliação de permissões canônicas específicas
        var canViewSalesCount = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiSalesCountView, cancellationToken);
        var canViewRevenue = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiRevenueView, cancellationToken);
        var canViewAverageTicket = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiAverageTicketView, cancellationToken);
        var canViewCanceledCount = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiCanceledCountView, cancellationToken);
        var canViewCanceledAmount = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiCanceledAmountView, cancellationToken);
        var canViewReceivedToday = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiReceivedTodayView, cancellationToken);
        var canViewCashBalance = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiCashBalanceView, cancellationToken);
        var canViewExpectedBalance = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiExpectedBalanceView, cancellationToken);
        var canViewDelinquencyAmount = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiDelinquencyAmountView, cancellationToken);
        var canViewDelinquentCount = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiDelinquentCountView, cancellationToken);
        var canViewLowStock = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiLowStockView, cancellationToken);
        var canViewCriticalStock = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiCriticalStockView, cancellationToken);
        var canViewNoTurnover = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiNoTurnoverView, cancellationToken);
        var canViewStockValue = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiStockValueView, cancellationToken);
        var canViewActiveCustomers = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiActiveCustomersView, cancellationToken);
        var canViewVipCustomers = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiVipCustomersView, cancellationToken);
        var canViewSalesTrend = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.ChartSalesTrendView, cancellationToken);
        var canViewCashFlow = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.ChartCashFlowView, cancellationToken);
        var canViewBirthdays = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.WidgetBirthdaysView, cancellationToken);
        var canViewSensitiveData = await HasPermissionAsync(tenantId, userId, Permissions.Customers.SensitiveDataView, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var todayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);
        var todayEnd = todayStart.AddDays(1);

        // Vendas do dia
        var salesToday = 0;
        var revenueToday = 0m;
        if (canViewSalesCount || canViewRevenue)
        {
            var salesTodayQuery = _dbContext.Sales
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= todayStart && s.SoldAt < todayEnd)
                .Where(s => !effectiveBranchId.HasValue || s.BranchId == effectiveBranchId.Value);

            if (canViewSalesCount)
            {
                salesToday = await salesTodayQuery.CountAsync(cancellationToken);
            }
            if (canViewRevenue)
            {
                revenueToday = await salesTodayQuery.SumAsync(s => s.TotalAmount, cancellationToken);
            }
        }

        // Vendas canceladas do dia
        var canceledTodayCount = 0;
        var canceledTodayAmount = 0m;
        if (canViewCanceledCount || canViewCanceledAmount)
        {
            var canceledQuery = _dbContext.Sales
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Status == "canceled" && s.UpdatedAt >= todayStart && s.UpdatedAt < todayEnd)
                .Where(s => !effectiveBranchId.HasValue || s.BranchId == effectiveBranchId.Value);

            if (canViewCanceledCount)
            {
                canceledTodayCount = await canceledQuery.CountAsync(cancellationToken);
            }
            if (canViewCanceledAmount)
            {
                canceledTodayAmount = await canceledQuery.SumAsync(s => s.TotalAmount, cancellationToken);
            }
        }

        // Clientes ativos
        var activeCustomers = 0;
        if (canViewActiveCustomers)
        {
            activeCustomers = await _dbContext.Customers
                .AsNoTracking()
                .Where(c => c.TenantId == tenantId && c.DeletedAt == null)
                .CountAsync(cancellationToken);
        }

        // Produtos com estoque baixo (menos que 10)
        var lowStockProducts = 0;
        if (canViewLowStock)
        {
            lowStockProducts = await _dbContext.StockBalances
                .AsNoTracking()
                .Include(sb => sb.Product)
                .Where(sb => sb.TenantId == tenantId && sb.PhysicalQuantity < 10)
                .Where(sb => !effectiveBranchId.HasValue || sb.BranchId == effectiveBranchId.Value)
                .CountAsync(cancellationToken);
        }

        // Vendas pendentes/em aberto (status draft)
        var pendingSales = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "draft")
            .Where(s => !effectiveBranchId.HasValue || s.BranchId == effectiveBranchId.Value)
            .CountAsync(cancellationToken);

        // Caixa atual (sessão aberta) - estritamente protegido por canViewCashBalance / canViewReceivedToday
        var cashAmount = 0m;
        var receivedTodayAmount = 0m;
        if (canViewCashBalance || canViewReceivedToday)
        {
            var currentCashSession = await _dbContext.CashSessions
                .AsNoTracking()
                .Where(cs => cs.TenantId == tenantId && cs.Status == "open")
                .Where(cs => !effectiveBranchId.HasValue || cs.BranchId == effectiveBranchId.Value)
                .FirstOrDefaultAsync(cancellationToken);

            if (currentCashSession != null)
            {
                var cashIn = await _dbContext.CashMovements
                    .AsNoTracking()
                    .Where(cm => cm.CashSessionId == currentCashSession.Id && cm.Type == "in")
                    .SumAsync(cm => cm.Amount, cancellationToken);

                var cashOut = await _dbContext.CashMovements
                    .AsNoTracking()
                    .Where(cm => cm.CashSessionId == currentCashSession.Id && cm.Type == "out")
                    .SumAsync(cm => cm.Amount, cancellationToken);

                if (canViewReceivedToday)
                {
                    receivedTodayAmount = cashIn;
                }

                if (canViewCashBalance)
                {
                    cashAmount = currentCashSession.OpeningAmount + cashIn - cashOut;
                }
            }
        }

        var strategicKpis = new object[]
        {
            new { id = "1", label = "Vendas hoje", value = canViewSalesCount ? salesToday.ToString() : "-", delta = "+0%", trend = "neutral" as string },
            new { id = "2", label = "Faturamento hoje", value = canViewRevenue ? revenueToday.ToString("C") : "-", delta = "+0%", trend = "neutral" as string },
            new { id = "3", label = "Clientes ativos", value = canViewActiveCustomers ? activeCustomers.ToString() : "-", delta = "+0%", trend = "neutral" as string },
            new { id = "4", label = "Estoque baixo", value = canViewLowStock ? lowStockProducts.ToString() : "-", delta = "+0%", trend = "warning" as string, tone = "warning" as string }
        };
        
        var operationalKpis = new object[]
        {
            new { id = "5", label = "Vendas pendentes", value = pendingSales.ToString(), delta = "+0%", trend = "neutral" as string },
            new { id = "6", label = "Caixa atual", value = canViewCashBalance ? cashAmount.ToString("C") : "-", delta = "+0%", trend = "neutral" as string }
        };
        
        // Evolução de vendas por dia da semana (últimos 7 dias)
        var salesEvolution = Array.Empty<object>();
        var salesTrend = new List<object>();
        if (canViewSalesTrend)
        {
            var weekStart = todayStart.AddDays(-6);
            var salesByDayRaw = await _dbContext.Sales
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= weekStart && s.SoldAt.HasValue)
                .Where(s => !effectiveBranchId.HasValue || s.BranchId == effectiveBranchId.Value)
                .Select(s => s.SoldAt)
                .ToListAsync(cancellationToken);

            var salesByDay = salesByDayRaw
                .GroupBy(s => s!.Value.DayOfWeek)
                .Select(g => new { DayOfWeek = g.Key, Count = g.Count() })
                .ToList();

            var salesByDayDict = salesByDay.ToDictionary(x => x.DayOfWeek, x => x.Count);

            salesEvolution = new object[]
            {
                new { label = "Seg", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Monday, 0) },
                new { label = "Ter", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Tuesday, 0) },
                new { label = "Qua", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Wednesday, 0) },
                new { label = "Qui", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Thursday, 0) },
                new { label = "Sex", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Friday, 0) },
                new { label = "Sáb", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Saturday, 0) },
                new { label = "Dom", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Sunday, 0) }
            };

            salesTrend = salesByDayDict.Select(kvp => (object)new {
                date = kvp.Key.ToString(),
                amount = kvp.Value * 500,
                count = kvp.Value
            }).ToList();
        }

        // Comparação mensal
        var monthlyComparison = Array.Empty<object>();
        if (canViewRevenue)
        {
            var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
            var week1Start = monthStart;
            var week2Start = monthStart.AddDays(7);
            var week3Start = monthStart.AddDays(14);
            var week4Start = monthStart.AddDays(21);
            var week5Start = monthStart.AddDays(28);

            var revenueWeek1 = await _dbContext.Sales
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= week1Start && s.SoldAt < week2Start && s.SoldAt.HasValue)
                .Where(s => !effectiveBranchId.HasValue || s.BranchId == effectiveBranchId.Value)
                .SumAsync(s => s.TotalAmount, cancellationToken);

            var revenueWeek2 = await _dbContext.Sales
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= week2Start && s.SoldAt < week3Start && s.SoldAt.HasValue)
                .Where(s => !effectiveBranchId.HasValue || s.BranchId == effectiveBranchId.Value)
                .SumAsync(s => s.TotalAmount, cancellationToken);

            var revenueWeek3 = await _dbContext.Sales
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= week3Start && s.SoldAt < week4Start && s.SoldAt.HasValue)
                .Where(s => !effectiveBranchId.HasValue || s.BranchId == effectiveBranchId.Value)
                .SumAsync(s => s.TotalAmount, cancellationToken);

            var revenueWeek4 = await _dbContext.Sales
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= week4Start && s.SoldAt < week5Start && s.SoldAt.HasValue)
                .Where(s => !effectiveBranchId.HasValue || s.BranchId == effectiveBranchId.Value)
                .SumAsync(s => s.TotalAmount, cancellationToken);

            monthlyComparison = new object[]
            {
                new { label = "Sem 1", value = revenueWeek1, value2 = revenueWeek1 * 0.9m },
                new { label = "Sem 2", value = revenueWeek2, value2 = revenueWeek2 * 0.9m },
                new { label = "Sem 3", value = revenueWeek3, value2 = revenueWeek3 * 0.9m },
                new { label = "Sem 4", value = revenueWeek4, value2 = revenueWeek4 * 0.9m }
            };
        }

        // Mix de pagamentos
        var paymentMix = Array.Empty<object>();
        if (canViewCashBalance || canViewReceivedToday)
        {
            var paymentPeriodStart = now.AddDays(-30);
            var paymentsByMethod = await _dbContext.SalePayments
                .AsNoTracking()
                .Where(sp => sp.TenantId == tenantId && sp.PaidAt >= paymentPeriodStart)
                .Where(sp => !effectiveBranchId.HasValue || sp.BranchId == effectiveBranchId.Value)
                .GroupBy(sp => sp.Method)
                .Select(g => new { Method = g.Key, Total = g.Sum(sp => sp.Amount) })
                .ToListAsync(cancellationToken);

            var paymentDict = paymentsByMethod.ToDictionary(x => x.Method.ToLower(), x => x.Total);

            paymentMix = new object[]
            {
                new { label = "Dinheiro", value = paymentDict.GetValueOrDefault("cash", 0m) },
                new { label = "Cartão", value = paymentDict.GetValueOrDefault("card", 0m) },
                new { label = "Pix", value = paymentDict.GetValueOrDefault("pix", 0m) },
                new { label = "Boleto", value = paymentDict.GetValueOrDefault("boleto", 0m) }
            };
        }

        var topCategories = new object[]
        {
            new { label = "Óculos", value = 0 },
            new { label = "Lentes", value = 0 },
            new { label = "Armações", value = 0 },
            new { label = "Acessórios", value = 0 }
        };

        // Progresso de meta mensal
        var currentMonthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var currentMonthEnd = currentMonthStart.AddMonths(1);
        var monthlyRevenue = 0m;
        if (canViewRevenue)
        {
            monthlyRevenue = await _dbContext.Sales
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= currentMonthStart && s.SoldAt < currentMonthEnd && s.SoldAt.HasValue)
                .Where(s => !effectiveBranchId.HasValue || s.BranchId == effectiveBranchId.Value)
                .SumAsync(s => s.TotalAmount, cancellationToken);
        }

        var goalProgress = new
        {
            label = "Meta mensal",
            current = monthlyRevenue,
            target = 10000m,
            unit = "R$"
        };

        var alerts = new object[]
        {
            new { id = "1", title = "Estoque baixo", subtitle = $"{lowStockProducts} produtos com estoque abaixo do mínimo", level = lowStockProducts > 0 ? "warning" : "ok" as string },
            new { id = "2", title = "Vendas pendentes", subtitle = $"{pendingSales} vendas aguardando finalização", level = pendingSales > 0 ? "info" : "ok" as string }
        };

        // Vendas recentes
        var recentSales = Array.Empty<object>();
        if (canViewSalesCount)
        {
            var recentSalesData = await _dbContext.Sales
                .AsNoTracking()
                .Include(s => s.Branch)
                .Include(s => s.Customer)
                .Include(s => s.SellerUser)
                .Where(s => s.TenantId == tenantId && s.Status == "completed")
                .Where(s => !effectiveBranchId.HasValue || s.BranchId == effectiveBranchId.Value)
                .OrderByDescending(s => s.SoldAt.HasValue ? s.SoldAt.Value : s.CreatedAt)
                .Take(10)
                .ToListAsync(cancellationToken);

            recentSales = recentSalesData.Select(s => (object)new
            {
                id = s.Id.ToString(),
                customer = s.Customer?.Name ?? "N/A",
                seller = s.SellerUser?.Name ?? "N/A",
                branch = s.Branch?.Name ?? "N/A",
                amount = canViewRevenue ? s.TotalAmount : 0m,
                paymentMethod = "N/A",
                status = "concluida",
                createdAt = s.SoldAt?.ToString("o") ?? s.CreatedAt.ToString("o")
            }).ToArray();
        }

        // Aniversariantes da semana (com proteção de dados de contato se canViewSensitiveData for false)
        var birthdays = Array.Empty<object>();
        if (canViewBirthdays)
        {
            var weekEnd = now.AddDays(7);
            var birthdaysThisWeek = await _dbContext.Customers
                .AsNoTracking()
                .Where(c => c.TenantId == tenantId && c.DeletedAt == null && c.BirthDate.HasValue)
                .Where(c => !effectiveBranchId.HasValue || c.OriginBranchId == effectiveBranchId.Value)
                .Where(c => c.BirthDate.Value.Month == now.Month || c.BirthDate.Value.Month == weekEnd.Month)
                .Where(c => c.BirthDate.Value.Day >= now.Day || c.BirthDate.Value.Day <= weekEnd.Day)
                .Select(c => new
                {
                    id = c.Id.ToString(),
                    name = c.Name,
                    birthDate = c.BirthDate,
                    phone = canViewSensitiveData ? c.Phone : null,
                    email = canViewSensitiveData ? c.Email : null
                })
                .OrderBy(c => c.birthDate.Value.Day)
                .ToListAsync(cancellationToken);

            birthdays = birthdaysThisWeek.Select(b => (object)new
            {
                id = b.id,
                name = b.name,
                date = b.birthDate?.ToString("dd/MM") ?? "N/A",
                phone = b.phone ?? "",
                email = b.email ?? ""
            }).ToArray();
        }

        return Ok(new
        {
            commercial = new
            {
                salesTodayCount = canViewSalesCount ? (int?)salesToday : null,
                salesTodayRevenue = canViewRevenue ? (decimal?)revenueToday : null,
                averageTicketToday = (canViewSalesCount && canViewRevenue && salesToday > 0) ? (decimal?)(revenueToday / salesToday) : null,
                canceledTodayCount = canViewCanceledCount ? (int?)canceledTodayCount : null,
                canceledTodayAmount = canViewCanceledAmount ? (decimal?)canceledTodayAmount : null
            },
            financial = new
            {
                receivedToday = canViewReceivedToday ? (decimal?)receivedTodayAmount : null,
                expectedBalance = canViewExpectedBalance ? (decimal?)cashAmount : null,
                actualBalance = canViewCashBalance ? (decimal?)cashAmount : null,
                delinquencyTotalAmount = canViewDelinquencyAmount ? (decimal?)0m : null,
                delinquentCustomersCount = canViewDelinquentCount ? (int?)0 : null
            },
            stock = new
            {
                lowStockCount = canViewLowStock ? (int?)lowStockProducts : null,
                criticalStockCount = canViewCriticalStock ? (int?)0 : null,
                noTurnoverCount = canViewNoTurnover ? (int?)0 : null,
                totalStockValue = canViewStockValue ? (decimal?)0m : null
            },
            customers = new
            {
                activeCustomersCount = canViewActiveCustomers ? (int?)activeCustomers : null,
                newCustomersCount = 0,
                vipCustomersCount = canViewVipCustomers ? (int?)0 : null,
                inactiveCustomersCount = 0
            },
            charts = new
            {
                salesTrend = canViewSalesTrend ? salesTrend : new List<object>(),
                cashFlowTrend = canViewCashFlow ? new object[] { } : new object[] { },
                stockAlerts = new object[] { },
                customerSegments = new object[] { }
            },
            
            role = "gerente",
            greeting = "Olá, bem-vindo ao dashboard",
            strategicKpis,
            operationalKpis,
            salesEvolution,
            monthlyComparison,
            paymentMix,
            topCategories,
            goalProgress,
            alerts,
            recentSales,
            birthdays
        });
    }

    [HttpGet("pending-orders")]
    public async Task<ActionResult<object>> PendingOrders(
        CancellationToken cancellationToken,
        [FromQuery] Guid? branchId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Customer)
            .Include(s => s.Items)
            .Where(s => s.TenantId == tenantId && s.Status == "draft")
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            page,
            pageSize,
            total
        });
    }

    [HttpGet("financial-summary")]
    [RequirePermission(Permissions.Finance.DashboardView)]
    public async Task<ActionResult<object>> FinancialSummary(
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // Resolução de escopo de filial seguro
        var branchScope = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);
        Guid? effectiveBranchId = branchId;
        if (branchScope.Mode == BranchScopeMode.Local && branchScope.LocalBranchId.HasValue)
        {
            effectiveBranchId = branchScope.LocalBranchId.Value;
        }
        else if (branchScope.Mode == BranchScopeMode.Group && effectiveBranchId.HasValue && !branchScope.AllowedBranchIds.Contains(effectiveBranchId.Value))
        {
            return Forbid();
        }

        var now = DateTimeOffset.UtcNow;
        var todayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var monthEnd = monthStart.AddMonths(1);

        var revenue = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= monthStart && s.SoldAt < monthEnd)
            .Where(s => !effectiveBranchId.HasValue || s.BranchId == effectiveBranchId.Value)
            .SumAsync(s => s.TotalAmount, cancellationToken);

        // Despesas (por enquanto não temos dados de despesas, retorna 0)
        var expenses = 0m;

        // Lucro
        var profit = revenue - expenses;

        // Fluxo de caixa (saldo de caixa aberto)
        var currentCashSession = await _dbContext.CashSessions
            .AsNoTracking()
            .Where(cs => cs.TenantId == tenantId && cs.Status == "open")
            .Where(cs => !effectiveBranchId.HasValue || cs.BranchId == effectiveBranchId.Value)
            .FirstOrDefaultAsync(cancellationToken);

        var cashFlow = currentCashSession?.OpeningAmount ?? 0m;

        if (currentCashSession != null)
        {
            var cashIn = await _dbContext.CashMovements
                .AsNoTracking()
                .Where(cm => cm.CashSessionId == currentCashSession.Id && cm.Type == "in")
                .SumAsync(cm => cm.Amount, cancellationToken);

            var cashOut = await _dbContext.CashMovements
                .AsNoTracking()
                .Where(cm => cm.CashSessionId == currentCashSession.Id && cm.Type == "out")
                .SumAsync(cm => cm.Amount, cancellationToken);

            cashFlow = cashFlow + cashIn - cashOut;
        }

        return Ok(new
        {
            revenue = revenue,
            expenses = expenses,
            profit = profit,
            cashFlow = cashFlow
        });
    }

    [HttpGet("seller-summary")]
    [RequirePermission(Permissions.Dashboard.View)]
    public async Task<ActionResult<object>> SellerSummary(
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // Resolução de BranchScope para garantir que o vendedor atua somente dentro de suas filiais autorizadas
        var branchScope = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);
        var allowedBranchIds = branchScope.AllowedBranchIds;

        // Verificação individual de PermissionKeys canônicas por indicador
        var canViewSalesCount = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiSalesCountView, cancellationToken) ||
                                await HasPermissionAsync(tenantId, userId, Permissions.Sales.View, cancellationToken);
        var canViewRevenue = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiRevenueView, cancellationToken);
        var canViewAverageTicket = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiAverageTicketView, cancellationToken) && canViewRevenue;
        var canViewCanceledCount = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiCanceledCountView, cancellationToken);
        var canViewCanceledAmount = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiCanceledAmountView, cancellationToken);
        var canViewGoals = await HasPermissionAsync(tenantId, userId, Permissions.Sales.GoalsView, cancellationToken);
        var canViewQuotes = await HasPermissionAsync(tenantId, userId, Permissions.Quotes.View, cancellationToken);
        var canViewOS = await HasPermissionAsync(tenantId, userId, Permissions.OS.View, cancellationToken);
        var canViewAppointments = await HasPermissionAsync(tenantId, userId, Permissions.Customers.AppointmentsView, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var todayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);
        var todayEnd = todayStart.AddDays(1);
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var monthEnd = monthStart.AddMonths(1);

        // Vendas do próprio vendedor hoje (criadas por ele ou atribuídas a ele, restritas ao tenant e filial autorizada)
        var mySalesCount = 0;
        var mySalesRevenue = 0m;
        if (canViewSalesCount || canViewRevenue)
        {
            var mySalesTodayQuery = _dbContext.Sales
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= todayStart && s.SoldAt < todayEnd)
                .Where(s => s.SellerUserId == userId || s.CreatedBy == userId);

            if (branchScope.Mode == BranchScopeMode.Local && branchScope.LocalBranchId.HasValue)
            {
                mySalesTodayQuery = mySalesTodayQuery.Where(s => s.BranchId == branchScope.LocalBranchId.Value);
            }
            else if (branchScope.Mode == BranchScopeMode.Group)
            {
                mySalesTodayQuery = mySalesTodayQuery.Where(s => allowedBranchIds.Contains(s.BranchId));
            }

            if (canViewSalesCount)
            {
                mySalesCount = await mySalesTodayQuery.CountAsync(cancellationToken);
            }
            if (canViewRevenue)
            {
                mySalesRevenue = await mySalesTodayQuery.SumAsync(s => s.TotalAmount, cancellationToken);
            }
        }
        var myAverageTicket = (canViewAverageTicket && mySalesCount > 0) ? (mySalesRevenue / mySalesCount) : 0m;

        // Vendas canceladas do vendedor hoje
        var myCanceledCount = 0;
        var myCanceledAmount = 0m;
        if (canViewCanceledCount || canViewCanceledAmount)
        {
            var myCanceledQuery = _dbContext.Sales
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Status == "canceled" && s.UpdatedAt >= todayStart && s.UpdatedAt < todayEnd)
                .Where(s => s.SellerUserId == userId || s.CreatedBy == userId);

            if (branchScope.Mode == BranchScopeMode.Local && branchScope.LocalBranchId.HasValue)
            {
                myCanceledQuery = myCanceledQuery.Where(s => s.BranchId == branchScope.LocalBranchId.Value);
            }
            else if (branchScope.Mode == BranchScopeMode.Group)
            {
                myCanceledQuery = myCanceledQuery.Where(s => allowedBranchIds.Contains(s.BranchId));
            }

            if (canViewCanceledCount)
            {
                myCanceledCount = await myCanceledQuery.CountAsync(cancellationToken);
            }
            if (canViewCanceledAmount)
            {
                myCanceledAmount = await myCanceledQuery.SumAsync(s => s.TotalAmount, cancellationToken);
            }
        }

        // Metas: somente se canViewGoals for true
        decimal? targetAmount = null;
        decimal? myMonthlyRevenue = null;
        decimal? achievedPercentage = null;
        decimal? remainingAmount = null;

        var userRecord = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == userId, cancellationToken);

        if (canViewGoals)
        {
            var periodKey = now.ToString("yyyy-MM");
            var myGoal = await _dbContext.SalesGoals
                .AsNoTracking()
                .Where(g => g.TenantId == tenantId && g.Status == "ACTIVE" && g.CompetencyPeriod == periodKey)
                .Where(g => g.SellerId == userId)
                .OrderByDescending(g => g.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (myGoal == null && userRecord?.PrimaryBranchId.HasValue == true)
            {
                myGoal = await _dbContext.SalesGoals
                    .AsNoTracking()
                    .Where(g => g.TenantId == tenantId && g.Status == "ACTIVE" && g.CompetencyPeriod == periodKey)
                    .Where(g => g.BranchId == userRecord.PrimaryBranchId.Value && g.SellerId == null)
                    .OrderByDescending(g => g.CreatedAt)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            var myMonthlySalesQuery = _dbContext.Sales
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= monthStart && s.SoldAt < monthEnd && s.SoldAt.HasValue)
                .Where(s => s.SellerUserId == userId || s.CreatedBy == userId);

            if (branchScope.Mode == BranchScopeMode.Local && branchScope.LocalBranchId.HasValue)
            {
                myMonthlySalesQuery = myMonthlySalesQuery.Where(s => s.BranchId == branchScope.LocalBranchId.Value);
            }
            else if (branchScope.Mode == BranchScopeMode.Group)
            {
                myMonthlySalesQuery = myMonthlySalesQuery.Where(s => allowedBranchIds.Contains(s.BranchId));
            }

            var monthlyRev = await myMonthlySalesQuery.SumAsync(s => s.TotalAmount, cancellationToken);
            var target = myGoal?.TargetAmount ?? 10000m;
            targetAmount = target;
            myMonthlyRevenue = monthlyRev;
            achievedPercentage = target > 0 ? Math.Round((monthlyRev / target) * 100m, 1) : 0m;
            remainingAmount = Math.Max(0m, target - monthlyRev);
        }

        // Ações rápidas de venda - checagem de permissão individual por ação
        int? readyForPickupCount = null;
        int? inProductionCount = null;
        if (canViewOS)
        {
            var osBaseQuery = _dbContext.OpticalWorkOrders
                .AsNoTracking()
                .Where(wo => wo.TenantId == tenantId);

            if (branchScope.Mode == BranchScopeMode.Local && branchScope.LocalBranchId.HasValue)
            {
                osBaseQuery = osBaseQuery.Where(wo => wo.BranchId == branchScope.LocalBranchId.Value);
            }
            else if (branchScope.Mode == BranchScopeMode.Group)
            {
                osBaseQuery = osBaseQuery.Where(wo => wo.BranchId.HasValue && allowedBranchIds.Contains(wo.BranchId.Value));
            }

            readyForPickupCount = await osBaseQuery
                .Where(wo => wo.Status == "ready" || wo.Status == "pronta")
                .CountAsync(cancellationToken);

            inProductionCount = await osBaseQuery
                .Where(wo => wo.Status == "lab" || wo.Status == "production" || wo.Status == "in_production" || wo.Status == "sent_to_lab")
                .CountAsync(cancellationToken);
        }

        int? openQuotesCount = null;
        if (canViewQuotes)
        {
            openQuotesCount = await _dbContext.Quotes
                .AsNoTracking()
                .Where(q => q.TenantId == tenantId && q.Status == "draft")
                .Where(q => q.CreatedBy == userId)
                .CountAsync(cancellationToken);
        }

        int? pendingAppointmentsCount = null;
        if (canViewAppointments)
        {
            var appQuery = _dbContext.CustomerAppointments
                .AsNoTracking()
                .Where(a => a.TenantId == tenantId && a.Status == "scheduled" && a.ScheduledAt >= todayStart && a.ScheduledAt < todayEnd);

            if (branchScope.Mode == BranchScopeMode.Local && branchScope.LocalBranchId.HasValue)
            {
                appQuery = appQuery.Where(a => a.BranchId == branchScope.LocalBranchId.Value);
            }
            else if (branchScope.Mode == BranchScopeMode.Group)
            {
                appQuery = appQuery.Where(a => allowedBranchIds.Contains(a.BranchId));
            }

            pendingAppointmentsCount = await appQuery.CountAsync(cancellationToken);
        }

        return Ok(new
        {
            salesTodayCount = canViewSalesCount ? (int?)mySalesCount : null,
            salesTodayRevenue = canViewRevenue ? (decimal?)mySalesRevenue : null,
            averageTicketToday = (canViewAverageTicket && mySalesCount > 0) ? (decimal?)myAverageTicket : null,
            canceledTodayCount = canViewCanceledCount ? (int?)myCanceledCount : null,
            canceledTodayAmount = canViewCanceledAmount ? (decimal?)myCanceledAmount : null,
            monthlyRevenue = myMonthlyRevenue,
            targetAmount = targetAmount,
            achievedPercentage = achievedPercentage,
            remainingAmount = remainingAmount,
            quickActions = new
            {
                readyForPickupCount,
                inProductionCount,
                openQuotesCount,
                pendingAppointmentsCount
            }
        });
    }

    [HttpGet("indicators")]
    [RequirePermission(Permissions.Dashboard.View)]
    public async Task<ActionResult<object>> Indicators(
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // Resolução do escopo de filial seguro
        var branchScope = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);
        var allowedBranchIds = branchScope.AllowedBranchIds;

        if (branchId.HasValue && !allowedBranchIds.Contains(branchId.Value))
        {
            return Forbid();
        }

        Guid? effectiveBranchId = branchId;
        if (branchScope.Mode == BranchScopeMode.Local && branchScope.LocalBranchId.HasValue)
        {
            effectiveBranchId = branchScope.LocalBranchId.Value;
        }

        // Permissões granulares de visualização
        var canViewSalesCount = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiSalesCountView, cancellationToken) ||
                                await HasPermissionAsync(tenantId, userId, Permissions.Sales.View, cancellationToken);
        var canViewRevenue = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiRevenueView, cancellationToken);
        var canViewAverageTicket = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiAverageTicketView, cancellationToken) && canViewRevenue;
        var canViewActiveCustomers = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiActiveCustomersView, cancellationToken) ||
                                     await HasPermissionAsync(tenantId, userId, Permissions.Customers.View, cancellationToken);
        var canViewCriticalStock = await HasPermissionAsync(tenantId, userId, Permissions.Dashboard.KpiCriticalStockView, cancellationToken) ||
                                   await HasPermissionAsync(tenantId, userId, Permissions.Stock.View, cancellationToken);
        var canViewFinancial = await HasPermissionAsync(tenantId, userId, Permissions.Finance.DashboardView, cancellationToken) ||
                               await HasPermissionAsync(tenantId, userId, Permissions.Finance.ReceivablesView, cancellationToken) ||
                               await HasPermissionAsync(tenantId, userId, Permissions.Finance.PayablesView, cancellationToken);
        var canViewOS = await HasPermissionAsync(tenantId, userId, Permissions.OS.View, cancellationToken);

        // Capacidade de visão global/equipe
        var canViewTeamOrAll = await HasPermissionAsync(tenantId, userId, Permissions.Reports.SalesView, cancellationToken) ||
                               await HasPermissionAsync(tenantId, userId, "sales.view.all", cancellationToken) ||
                               await HasPermissionAsync(tenantId, userId, "sales.manage", cancellationToken);

        // Se for perfil estritamente individual de vendedor (sem capacidade de equipe), restringe ao vendedor responsável
        var isPersonalSalesOnly = !canViewTeamOrAll && canViewSalesCount;

        var now = DateTimeOffset.UtcNow;
        var todayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);
        var todayEnd = todayStart.AddDays(1);
        var yesterdayStart = todayStart.AddDays(-1);
        var todayDateOnly = DateOnly.FromDateTime(now.DateTime);

        // Base de Vendas filtrada por Tenant e Escopo de Filial
        var salesBaseQuery = _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId);

        if (effectiveBranchId.HasValue)
        {
            salesBaseQuery = salesBaseQuery.Where(s => s.BranchId == effectiveBranchId.Value);
        }
        else if (branchScope.Mode == BranchScopeMode.Local && branchScope.LocalBranchId.HasValue)
        {
            salesBaseQuery = salesBaseQuery.Where(s => s.BranchId == branchScope.LocalBranchId.Value);
        }
        else if (branchScope.Mode == BranchScopeMode.Group)
        {
            salesBaseQuery = salesBaseQuery.Where(s => allowedBranchIds.Contains(s.BranchId));
        }

        // Vínculo real de vendedor responsável (SellerUserId prioritário, fallback CreatedBy)
        if (isPersonalSalesOnly)
        {
            salesBaseQuery = salesBaseQuery.Where(s => (s.SellerUserId.HasValue ? s.SellerUserId.Value == userId : s.CreatedBy == userId));
        }

        // 1. Vendas hoje e ontem (comparações de crescimento)
        int? salesToday = null;
        decimal? salesGrowth = null;
        if (canViewSalesCount)
        {
            var countToday = await salesBaseQuery
                .Where(s => s.Status == "completed" && s.SoldAt >= todayStart && s.SoldAt < todayEnd)
                .CountAsync(cancellationToken);

            var countYesterday = await salesBaseQuery
                .Where(s => s.Status == "completed" && s.SoldAt >= yesterdayStart && s.SoldAt < todayStart)
                .CountAsync(cancellationToken);

            salesToday = countToday;
            salesGrowth = countYesterday == 0 ? 0m : ((decimal)(countToday - countYesterday) / countYesterday) * 100m;
        }

        // 2. Taxa de conversão (vendas concluídas / total de vendas criadas no período)
        decimal? conversionRate = null;
        if (canViewSalesCount)
        {
            var completedCount = await salesBaseQuery
                .Where(s => s.Status == "completed" && s.CreatedAt >= todayStart && s.CreatedAt < todayEnd)
                .CountAsync(cancellationToken);

            var totalCreated = await salesBaseQuery
                .Where(s => s.CreatedAt >= todayStart && s.CreatedAt < todayEnd)
                .CountAsync(cancellationToken);

            conversionRate = totalCreated == 0 ? 0m : ((decimal)completedCount / totalCreated) * 100m;
        }

        // 3. Faturamento e Ticket Médio
        decimal? revenueToday = null;
        decimal? averageTicket = null;
        if (canViewRevenue)
        {
            revenueToday = await salesBaseQuery
                .Where(s => s.Status == "completed" && s.SoldAt >= todayStart && s.SoldAt < todayEnd)
                .SumAsync(s => s.TotalAmount, cancellationToken);

            if (canViewAverageTicket && salesToday.HasValue)
            {
                averageTicket = salesToday.Value == 0 ? 0m : revenueToday.Value / salesToday.Value;
            }
        }

        // 4. Clientes ativos e retenção
        int? activeCustomers = null;
        decimal? customerRetention = null;
        if (canViewActiveCustomers)
        {
            var customersQuery = _dbContext.Customers
                .AsNoTracking()
                .Where(c => c.TenantId == tenantId && c.DeletedAt == null);

            if (effectiveBranchId.HasValue)
            {
                customersQuery = customersQuery.Where(c => !c.OriginBranchId.HasValue || c.OriginBranchId == effectiveBranchId.Value);
            }

            activeCustomers = await customersQuery.CountAsync(cancellationToken);

            var retentionPeriodStart = todayStart.AddDays(-30);
            var customersWithMultiplePurchases = await salesBaseQuery
                .Where(s => s.Status == "completed" && s.SoldAt >= retentionPeriodStart && s.CustomerId.HasValue)
                .GroupBy(s => s.CustomerId)
                .Where(g => g.Count() > 1)
                .CountAsync(cancellationToken);

            customerRetention = (activeCustomers.Value == 0) ? 0m : ((decimal)customersWithMultiplePurchases / activeCustomers.Value) * 100m;
        }

        // 5. Tendência de Pendências Financeiras e Contas Vencidas (Protegidas por canViewFinancial)
        object[]? overdueTrend = null;
        object[]? overdueAccounts = null;
        if (canViewFinancial)
        {
            var payablesQuery = _dbContext.FinancialPayables
                .AsNoTracking()
                .Include(p => p.Supplier)
                .Where(p => p.TenantId == tenantId && p.Status != "PAID" && p.Status != "CANCELED");

            var receivablesQuery = _dbContext.FinancialReceivables
                .AsNoTracking()
                .Include(r => r.Customer)
                .Where(r => r.TenantId == tenantId && r.Status != "PAID" && r.Status != "CANCELED");

            if (effectiveBranchId.HasValue)
            {
                payablesQuery = payablesQuery.Where(p => p.BranchId == effectiveBranchId.Value);
                receivablesQuery = receivablesQuery.Where(r => r.BranchId == effectiveBranchId.Value);
            }
            else if (branchScope.Mode == BranchScopeMode.Local && branchScope.LocalBranchId.HasValue)
            {
                payablesQuery = payablesQuery.Where(p => p.BranchId == branchScope.LocalBranchId.Value);
                receivablesQuery = receivablesQuery.Where(r => r.BranchId == branchScope.LocalBranchId.Value);
            }
            else if (branchScope.Mode == BranchScopeMode.Group)
            {
                payablesQuery = payablesQuery.Where(p => allowedBranchIds.Contains(p.BranchId));
                receivablesQuery = receivablesQuery.Where(r => allowedBranchIds.Contains(r.BranchId));
            }

            // Gráfico de tendência (últimos 7 dias de pendências por dia de vencimento)
            var days = new[] { "Seg", "Ter", "Qua", "Qui", "Sex", "Sáb", "Dom" };
            var trendPoints = new List<object>();
            for (int i = 6; i >= 0; i--)
            {
                var targetDate = todayDateOnly.AddDays(-i);
                var dayName = targetDate.ToString("ddd", new System.Globalization.CultureInfo("pt-BR"));
                dayName = char.ToUpper(dayName[0]) + dayName.Substring(1).TrimEnd('.');

                var pendingCount = await receivablesQuery.CountAsync(r => r.DueDate == targetDate, cancellationToken);
                trendPoints.Add(new { label = dayName, value = pendingCount });
            }
            overdueTrend = trendPoints.ToArray();

            // Tabela de contas vencidas e a vencer hoje (Pagar e Receber)
            var overdueRecs = await receivablesQuery
                .Where(r => r.DueDate <= todayDateOnly)
                .OrderBy(r => r.DueDate)
                .Take(5)
                .Select(r => new
                {
                    id = r.Id.ToString(),
                    supplierOrCustomer = r.Customer != null ? r.Customer.Name : (r.Description ?? "Recebimento"),
                    type = "receber",
                    amount = (double)r.Amount,
                    dueDate = r.DueDate.ToString("yyyy-MM-dd"),
                    status = r.DueDate < todayDateOnly ? "vencida" : "vence_hoje"
                })
                .ToListAsync(cancellationToken);

            var overduePays = await payablesQuery
                .Where(p => p.DueDate <= todayDateOnly)
                .OrderBy(p => p.DueDate)
                .Take(5)
                .Select(p => new
                {
                    id = p.Id.ToString(),
                    supplierOrCustomer = p.Supplier != null ? p.Supplier.Name : (p.Description ?? "Pagamento"),
                    type = "pagar",
                    amount = (double)p.Amount,
                    dueDate = p.DueDate.ToString("yyyy-MM-dd"),
                    status = p.DueDate < todayDateOnly ? "vencida" : "vence_hoje"
                })
                .ToListAsync(cancellationToken);

            overdueAccounts = overdueRecs.Concat(overduePays).OrderBy(x => x.dueDate).Take(8).ToArray();
        }

        // 6. Ordens de Serviço (Protegidas por canViewOS)
        object[]? serviceOrdersByStage = null;
        object[]? serviceOrdersList = null;
        if (canViewOS)
        {
            var woQuery = _dbContext.OpticalWorkOrders
                .AsNoTracking()
                .Include(w => w.Customer)
                .Include(w => w.Laboratory)
                .Where(w => w.TenantId == tenantId);

            if (effectiveBranchId.HasValue)
            {
                woQuery = woQuery.Where(w => w.BranchId == effectiveBranchId.Value);
            }
            else if (branchScope.Mode == BranchScopeMode.Local && branchScope.LocalBranchId.HasValue)
            {
                woQuery = woQuery.Where(w => w.BranchId == branchScope.LocalBranchId.Value);
            }
            else if (branchScope.Mode == BranchScopeMode.Group)
            {
                woQuery = woQuery.Where(w => !w.BranchId.HasValue || allowedBranchIds.Contains(w.BranchId.Value));
            }

            // Se for vendedor pessoal, limita às OS vinculadas às vendas do vendedor
            if (isPersonalSalesOnly)
            {
                var mySaleIds = await salesBaseQuery.Select(s => s.Id).ToListAsync(cancellationToken);
                woQuery = woQuery.Where(w => w.SaleId.HasValue && mySaleIds.Contains(w.SaleId.Value));
            }

            var openCount = await woQuery.CountAsync(w => w.Status == "draft" || w.Status == "awaiting_approval" || w.Status == "awaiting_lab", cancellationToken);
            var prodCount = await woQuery.CountAsync(w => w.Status == "in_production" || w.Status == "sent_to_lab", cancellationToken);
            var transCount = await woQuery.CountAsync(w => w.Status == "received_from_lab" || w.Status == "ready_for_assembly", cancellationToken);
            var readyCount = await woQuery.CountAsync(w => w.Status == "assembled" || w.Status == "ready_for_delivery", cancellationToken);
            var lateCount = await woQuery.CountAsync(w => w.ExpectedDeliveryDate.HasValue && w.ExpectedDeliveryDate.Value < now.DateTime && w.Status != "delivered" && w.Status != "cancelled", cancellationToken);

            serviceOrdersByStage = new object[]
            {
                new { label = "Aberta", value = openCount },
                new { label = "Em produção", value = prodCount },
                new { label = "Em transporte", value = transCount },
                new { label = "Pronta", value = readyCount },
                new { label = "Atrasada", value = lateCount }
            };

            var recentWos = await woQuery
                .OrderByDescending(w => w.CreatedAt)
                .Take(6)
                .ToListAsync(cancellationToken);

            serviceOrdersList = recentWos.Select(w =>
            {
                var isLate = w.ExpectedDeliveryDate.HasValue && w.ExpectedDeliveryDate.Value < now.DateTime && w.Status != "delivered" && w.Status != "cancelled";
                var daysLate = isLate ? (int?)(now.DateTime - w.ExpectedDeliveryDate!.Value).TotalDays : null;
                string mappedStage = w.Status switch
                {
                    "draft" or "awaiting_approval" or "awaiting_lab" => "aberta",
                    "in_production" or "sent_to_lab" => "em_producao",
                    "received_from_lab" or "ready_for_assembly" => "em_transporte",
                    "assembled" or "ready_for_delivery" => "pronta",
                    _ when isLate => "atrasada",
                    _ => "aberta"
                };

                return new
                {
                    id = w.Id.ToString(),
                    code = w.TrackingCode ?? w.Id.ToString().Substring(0, 8),
                    customer = w.Customer?.Name ?? "Cliente",
                    lab = w.Laboratory?.Name ?? "Lab Central",
                    stage = mappedStage,
                    promisedAt = (w.PromisedDate ?? w.ExpectedDeliveryDate ?? now.DateTime).ToString("yyyy-MM-dd"),
                    daysLate = daysLate
                };
            }).ToArray();
        }

        // 7. Estoque Crítico (Protegido por canViewCriticalStock)
        object[]? criticalStock = null;
        int? criticalStockCount = null;
        if (canViewCriticalStock)
        {
            var stockQuery = _dbContext.StockBalances
                .AsNoTracking()
                .Include(sb => sb.Product)
                .Where(sb => sb.TenantId == tenantId && sb.PhysicalQuantity < 10);

            if (effectiveBranchId.HasValue)
            {
                stockQuery = stockQuery.Where(sb => sb.BranchId == effectiveBranchId.Value);
            }
            else if (branchScope.Mode == BranchScopeMode.Local && branchScope.LocalBranchId.HasValue)
            {
                stockQuery = stockQuery.Where(sb => sb.BranchId == branchScope.LocalBranchId.Value);
            }
            else if (branchScope.Mode == BranchScopeMode.Group)
            {
                stockQuery = stockQuery.Where(sb => allowedBranchIds.Contains(sb.BranchId));
            }

            var criticalStockRows = await stockQuery.Take(10).ToListAsync(cancellationToken);
            criticalStockCount = await stockQuery.CountAsync(cancellationToken);

            criticalStock = criticalStockRows.Select(sb => new
            {
                id = sb.Id.ToString(),
                sku = sb.Product?.Sku ?? "N/A",
                product = sb.Product?.Name ?? "N/A",
                location = effectiveBranchId?.ToString() ?? "Matriz",
                onHand = (int)sb.PhysicalQuantity,
                min = 10,
                status = sb.PhysicalQuantity == 0 ? "zerado" : "critico"
            }).ToArray();
        }

        // Montagem de KPIs dinâmicos e autorizados (com id e contratos canônicos)
        var kpiList = new List<object>();

        if (canViewSalesCount && salesToday.HasValue)
        {
            kpiList.Add(new
            {
                id = "1",
                label = isPersonalSalesOnly ? "Minhas vendas hoje" : "Vendas hoje",
                value = salesToday.Value.ToString(),
                delta = salesGrowth.HasValue ? (salesGrowth.Value >= 0 ? $"+{salesGrowth.Value:F1}%" : $"{salesGrowth.Value:F1}%") : null,
                trend = salesGrowth.HasValue ? (salesGrowth.Value >= 0 ? "up" : "down") : "neutral"
            });

            if (conversionRate.HasValue)
            {
                kpiList.Add(new
                {
                    id = "2",
                    label = "Taxa conversão",
                    value = $"{conversionRate.Value:F1}%",
                    delta = "+0%",
                    trend = "neutral"
                });
            }
        }

        if (canViewAverageTicket && averageTicket.HasValue)
        {
            kpiList.Add(new
            {
                id = "3",
                label = isPersonalSalesOnly ? "Meu ticket médio" : "Ticket médio",
                value = averageTicket.Value.ToString("C", new System.Globalization.CultureInfo("pt-BR")),
                delta = "+0%",
                trend = "neutral"
            });
        }

        if (canViewActiveCustomers && customerRetention.HasValue && activeCustomers.HasValue)
        {
            kpiList.Add(new
            {
                id = "4",
                label = "Retenção clientes",
                value = $"{customerRetention.Value:F1}%",
                delta = "+0%",
                trend = "neutral"
            });

            kpiList.Add(new
            {
                id = "5",
                label = "Clientes ativos",
                value = activeCustomers.Value.ToString(),
                delta = "+0%",
                trend = "neutral"
            });
        }

        if (canViewCriticalStock && criticalStockCount.HasValue)
        {
            kpiList.Add(new
            {
                id = "6",
                label = "Estoque crítico",
                value = criticalStockCount.Value.ToString(),
                delta = criticalStockCount.Value > 0 ? "warning" : "ok",
                trend = criticalStockCount.Value > 0 ? "down" : "neutral",
                tone = criticalStockCount.Value > 0 ? "warning" : "default"
            });
        }

        return Ok(new
        {
            role = isPersonalSalesOnly ? "vendedor" : "gerente",
            title = isPersonalSalesOnly ? "Indicadores Pessoais de Vendas" : "Indicadores Operacionais e Estratégicos",
            subtitle = isPersonalSalesOnly ? "Desempenho comercial individual e acompanhamento de OS" : "Visão de performance operacional, logística e financeira",
            kpis = kpiList.ToArray(),
            overdueTrend = overdueTrend ?? Array.Empty<object>(),
            serviceOrdersByStage = serviceOrdersByStage ?? Array.Empty<object>(),
            overdueAccounts = overdueAccounts ?? Array.Empty<object>(),
            serviceOrders = serviceOrdersList ?? Array.Empty<object>(),
            criticalStock = criticalStock ?? Array.Empty<object>()
        });
    }
}
