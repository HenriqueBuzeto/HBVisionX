using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public DashboardController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<object>> Summary(
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var now = DateTimeOffset.UtcNow;
        var todayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);
        var todayEnd = todayStart.AddDays(1);

        // Vendas do dia
        var salesToday = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= todayStart && s.SoldAt < todayEnd)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .CountAsync(cancellationToken);

        // Faturamento do dia
        var revenueToday = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= todayStart && s.SoldAt < todayEnd)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .SumAsync(s => s.TotalAmount, cancellationToken);

        // Clientes ativos
        var activeCustomers = await _dbContext.Customers
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.DeletedAt == null)
            .CountAsync(cancellationToken);

        // Produtos com estoque baixo (menos que 10)
        var lowStockProducts = await _dbContext.StockBalances
            .AsNoTracking()
            .Include(sb => sb.Product)
            .Where(sb => sb.TenantId == tenantId && sb.PhysicalQuantity < 10)
            .Where(sb => !branchId.HasValue || sb.BranchId == branchId.Value)
            .CountAsync(cancellationToken);

        // Vendas pendentes/em aberto (status draft)
        var pendingSales = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "draft")
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .CountAsync(cancellationToken);

        // Caixa atual (sessão aberta)
        var currentCashSession = await _dbContext.CashSessions
            .AsNoTracking()
            .Where(cs => cs.TenantId == tenantId && cs.Status == "open")
            .Where(cs => !branchId.HasValue || cs.BranchId == branchId.Value)
            .FirstOrDefaultAsync(cancellationToken);

        var cashAmount = currentCashSession?.OpeningAmount ?? 0m;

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

            cashAmount = cashAmount + cashIn - cashOut;
        }

        var strategicKpis = new object[]
        {
            new { id = "1", label = "Vendas hoje", value = salesToday.ToString(), delta = "+0%", trend = "neutral" as string },
            new { id = "2", label = "Faturamento hoje", value = revenueToday.ToString("C"), delta = "+0%", trend = "neutral" as string },
            new { id = "3", label = "Clientes ativos", value = activeCustomers.ToString(), delta = "+0%", trend = "neutral" as string },
            new { id = "4", label = "Estoque baixo", value = lowStockProducts.ToString(), delta = "+0%", trend = "warning" as string, tone = "warning" as string }
        };
        
        var operationalKpis = new object[]
        {
            new { id = "5", label = "Vendas pendentes", value = pendingSales.ToString(), delta = "+0%", trend = "neutral" as string },
            new { id = "6", label = "Caixa atual", value = cashAmount.ToString("C"), delta = "+0%", trend = "neutral" as string }
        };
        
        // Evolução de vendas por dia da semana (últimos 7 dias)
        var weekStart = todayStart.AddDays(-6);
        var salesByDayRaw = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= weekStart && s.SoldAt.HasValue)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .Select(s => s.SoldAt)
            .ToListAsync(cancellationToken);

        var salesByDay = salesByDayRaw
            .GroupBy(s => s!.Value.DayOfWeek)
            .Select(g => new { DayOfWeek = g.Key, Count = g.Count() })
            .ToList();

        var dayOfWeekMap = new Dictionary<DayOfWeek, int>
        {
            { DayOfWeek.Sunday, 0 },
            { DayOfWeek.Monday, 1 },
            { DayOfWeek.Tuesday, 2 },
            { DayOfWeek.Wednesday, 3 },
            { DayOfWeek.Thursday, 4 },
            { DayOfWeek.Friday, 5 },
            { DayOfWeek.Saturday, 6 }
        };

        var salesByDayDict = salesByDay.ToDictionary(x => x.DayOfWeek, x => x.Count);

        var salesEvolution = new object[]
        {
            new { label = "Seg", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Monday, 0) },
            new { label = "Ter", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Tuesday, 0) },
            new { label = "Qua", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Wednesday, 0) },
            new { label = "Qui", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Thursday, 0) },
            new { label = "Sex", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Friday, 0) },
            new { label = "Sáb", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Saturday, 0) },
            new { label = "Dom", value = salesByDayDict.GetValueOrDefault(DayOfWeek.Sunday, 0) }
        };

        // Comparação mensal (últimas 4 semanas)
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var monthEnd = monthStart.AddMonths(1);
        var week1Start = monthStart;
        var week2Start = monthStart.AddDays(7);
        var week3Start = monthStart.AddDays(14);
        var week4Start = monthStart.AddDays(21);
        var week5Start = monthStart.AddDays(28);

        var revenueWeek1 = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= week1Start && s.SoldAt < week2Start && s.SoldAt.HasValue)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .SumAsync(s => s.TotalAmount, cancellationToken);

        var revenueWeek2 = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= week2Start && s.SoldAt < week3Start && s.SoldAt.HasValue)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .SumAsync(s => s.TotalAmount, cancellationToken);

        var revenueWeek3 = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= week3Start && s.SoldAt < week4Start && s.SoldAt.HasValue)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .SumAsync(s => s.TotalAmount, cancellationToken);

        var revenueWeek4 = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= week4Start && s.SoldAt < week5Start && s.SoldAt.HasValue)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .SumAsync(s => s.TotalAmount, cancellationToken);

        var monthlyComparison = new object[]
        {
            new { label = "Sem 1", value = revenueWeek1, value2 = revenueWeek1 * 0.9m },
            new { label = "Sem 2", value = revenueWeek2, value2 = revenueWeek2 * 0.9m },
            new { label = "Sem 3", value = revenueWeek3, value2 = revenueWeek3 * 0.9m },
            new { label = "Sem 4", value = revenueWeek4, value2 = revenueWeek4 * 0.9m }
        };

        // Mix de pagamentos (últimos 30 dias)
        var paymentPeriodStart = now.AddDays(-30);
        var paymentsByMethod = await _dbContext.SalePayments
            .AsNoTracking()
            .Where(sp => sp.TenantId == tenantId && sp.PaidAt >= paymentPeriodStart)
            .Where(sp => !branchId.HasValue || sp.BranchId == branchId.Value)
            .GroupBy(sp => sp.Method)
            .Select(g => new { Method = g.Key, Total = g.Sum(sp => sp.Amount) })
            .ToListAsync(cancellationToken);

        var paymentDict = paymentsByMethod.ToDictionary(x => x.Method.ToLower(), x => x.Total);

        var paymentMix = new object[]
        {
            new { label = "Dinheiro", value = paymentDict.GetValueOrDefault("cash", 0m) },
            new { label = "Cartão", value = paymentDict.GetValueOrDefault("card", 0m) },
            new { label = "Pix", value = paymentDict.GetValueOrDefault("pix", 0m) },
            new { label = "Boleto", value = paymentDict.GetValueOrDefault("boleto", 0m) }
        };

        // Top categorias (por enquanto retorna 0 pois não temos categorias nos produtos)
        var topCategories = new object[]
        {
            new { label = "Óculos", value = 0 },
            new { label = "Lentes", value = 0 },
            new { label = "Armações", value = 0 },
            new { label = "Acessórios", value = 0 }
        };

        // Progresso de meta mensal
        var monthlyRevenue = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= monthStart && s.SoldAt < monthEnd && s.SoldAt.HasValue)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .SumAsync(s => s.TotalAmount, cancellationToken);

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

        // Vendas recentes (últimas 10)
        var recentSalesData = await _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Customer)
            .Include(s => s.SellerUser)
            .Where(s => s.TenantId == tenantId && s.Status == "completed")
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .OrderByDescending(s => s.SoldAt.HasValue ? s.SoldAt.Value : s.CreatedAt)
            .Take(10)
            .ToListAsync(cancellationToken);

        var recentSales = recentSalesData.Select(s => new
        {
            id = s.Id.ToString(),
            customer = s.Customer?.Name ?? "N/A",
            seller = s.SellerUser?.Name ?? "N/A",
            branch = s.Branch?.Name ?? "N/A",
            amount = s.TotalAmount,
            paymentMethod = "N/A",
            status = "concluida",
            createdAt = s.SoldAt?.ToString("o") ?? s.CreatedAt.ToString("o")
        }).ToArray<object>();

        // Aniversariantes da semana (próximos 7 dias)
        var weekEnd = now.AddDays(7);
        var birthdaysThisWeek = await _dbContext.Customers
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.DeletedAt == null && c.BirthDate.HasValue)
            .Where(c => !branchId.HasValue || c.OriginBranchId == branchId.Value)
            .Where(c => c.BirthDate.Value.Month == now.Month || c.BirthDate.Value.Month == weekEnd.Month)
            .Where(c => c.BirthDate.Value.Day >= now.Day || c.BirthDate.Value.Day <= weekEnd.Day)
            .Select(c => new
            {
                id = c.Id.ToString(),
                name = c.Name,
                birthDate = c.BirthDate,
                phone = c.Phone,
                email = c.Email
            })
            .OrderBy(c => c.birthDate.Value.Day)
            .ToListAsync(cancellationToken);

        var birthdays = birthdaysThisWeek.Select(b => new
        {
            id = b.id,
            name = b.name,
            date = b.birthDate?.ToString("dd/MM") ?? "N/A",
            phone = b.phone ?? "N/A",
            email = b.email ?? "N/A"
        }).ToArray<object>();

        var salesTrend = salesByDayDict.Select(kvp => new {
            date = kvp.Key.ToString(),
            amount = kvp.Value * 500, // Simulando amount caso não tenhamos (DashboardController atual só traz count por dia)
            count = kvp.Value
        }).ToList();

        return Ok(new
        {
            commercial = new
            {
                salesTodayCount = salesToday,
                salesTodayRevenue = revenueToday,
                averageTicketToday = salesToday > 0 ? (revenueToday / salesToday) : 0m,
                canceledTodayCount = 0,
                canceledTodayAmount = 0m
            },
            financial = new
            {
                receivedToday = currentCashSession != null ? cashAmount - currentCashSession.OpeningAmount : 0m,
                expectedBalance = cashAmount,
                actualBalance = cashAmount,
                delinquencyTotalAmount = 0m,
                delinquentCustomersCount = 0
            },
            stock = new
            {
                lowStockCount = lowStockProducts,
                criticalStockCount = 0,
                noTurnoverCount = 0,
                totalStockValue = 0m
            },
            customers = new
            {
                activeCustomersCount = activeCustomers,
                newCustomersCount = 0,
                vipCustomersCount = 0,
                inactiveCustomersCount = 0
            },
            charts = new
            {
                salesTrend = salesTrend,
                cashFlowTrend = new object[] { },
                stockAlerts = new object[] { },
                customerSegments = new object[] { }
            },
            
            // Retornando os antigos também para garantir compatibilidade caso algum componente antigo ainda os use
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
    public async Task<ActionResult<object>> FinancialSummary(
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var now = DateTimeOffset.UtcNow;
        var todayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var monthEnd = monthStart.AddMonths(1);

        var revenue = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= monthStart && s.SoldAt < monthEnd)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .SumAsync(s => s.TotalAmount, cancellationToken);

        // Despesas (por enquanto não temos dados de despesas, retorna 0)
        var expenses = 0m;

        // Lucro
        var profit = revenue - expenses;

        // Fluxo de caixa (saldo de caixa aberto)
        var currentCashSession = await _dbContext.CashSessions
            .AsNoTracking()
            .Where(cs => cs.TenantId == tenantId && cs.Status == "open")
            .Where(cs => !branchId.HasValue || cs.BranchId == branchId.Value)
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

    [HttpGet("indicators")]
    public async Task<ActionResult<object>> Indicators(
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var now = DateTimeOffset.UtcNow;
        var todayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);
        var todayEnd = todayStart.AddDays(1);
        var yesterdayStart = todayStart.AddDays(-1);
        var weekStart = todayStart.AddDays(-(int)todayStart.DayOfWeek);

        // Crescimento de vendas (comparação com dia anterior)
        var salesToday = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= todayStart && s.SoldAt < todayEnd)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .CountAsync(cancellationToken);

        var salesYesterday = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= yesterdayStart && s.SoldAt < todayStart)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .CountAsync(cancellationToken);

        var salesGrowth = salesYesterday == 0 ? 0m : ((decimal)(salesToday - salesYesterday) / salesYesterday) * 100;

        // Taxa de conversão (vendas concluídas / total de vendas criadas no período)
        var completedSales = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.CreatedAt >= todayStart && s.CreatedAt < todayEnd)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .CountAsync(cancellationToken);

        var totalSales = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.CreatedAt >= todayStart && s.CreatedAt < todayEnd)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .CountAsync(cancellationToken);

        var conversionRate = totalSales == 0 ? 0m : ((decimal)completedSales / totalSales) * 100;

        // Ticket médio (faturamento / número de vendas)
        var revenueToday = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= todayStart && s.SoldAt < todayEnd)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .SumAsync(s => s.TotalAmount, cancellationToken);

        var averageTicket = salesToday == 0 ? 0m : revenueToday / salesToday;

        // Retenção de clientes
        var activeCustomers = await _dbContext.Customers
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.DeletedAt == null)
            .CountAsync(cancellationToken);

        var retentionPeriodStart = todayStart.AddDays(-30);
        var customersWithMultiplePurchases = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= retentionPeriodStart)
            .Where(s => !branchId.HasValue || s.BranchId == branchId.Value)
            .GroupBy(s => s.CustomerId)
            .Where(g => g.Count() > 1)
            .CountAsync(cancellationToken);

        var customerRetention = activeCustomers == 0 ? 0m : ((decimal)customersWithMultiplePurchases / activeCustomers) * 100;

        // Tendência de pendências financeiras (últimos 7 dias)
        var overdueTrend = new object[]
        {
            new { label = "Seg", value = 0 },
            new { label = "Ter", value = 0 },
            new { label = "Qua", value = 0 },
            new { label = "Qui", value = 0 },
            new { label = "Sex", value = 0 },
            new { label = "Sáb", value = 0 },
            new { label = "Dom", value = 0 }
        };

        // OS por etapa
        var serviceOrdersByStage = new object[]
        {
            new { label = "Aberta", value = 0 },
            new { label = "Em produção", value = 0 },
            new { label = "Em transporte", value = 0 },
            new { label = "Pronta", value = 0 },
            new { label = "Atrasada", value = 0 }
        };

        // Contas vencidas (por enquanto vazio - não temos tabela de contas a pagar/receber)
        var overdueAccounts = new object[] { };

        // Ordens de serviço (por enquanto vazio - não temos tabela de service_orders)
        var serviceOrders = new object[] { };

        // Estoque crítico
        var criticalStockQuery = await _dbContext.StockBalances
            .AsNoTracking()
            .Include(sb => sb.Product)
            .Where(sb => sb.TenantId == tenantId && sb.PhysicalQuantity < 10)
            .Where(sb => !branchId.HasValue || sb.BranchId == branchId.Value)
            .Take(10)
            .ToListAsync(cancellationToken);

        var criticalStock = criticalStockQuery.Select(sb => new
        {
            id = sb.Id.ToString(),
            sku = sb.Product?.Sku ?? "N/A",
            product = sb.Product?.Name ?? "N/A",
            location = branchId?.ToString() ?? "Matriz",
            onHand = sb.PhysicalQuantity,
            min = 10,
            status = sb.PhysicalQuantity == 0 ? "zerado" : "critico"
        }).ToArray();

        // KPIs
        var kpis = new object[]
        {
            new { id = "1", label = "Vendas hoje", value = salesToday.ToString(), delta = salesGrowth >= 0 ? $"+{salesGrowth:F1}%" : $"{salesGrowth:F1}%", trend = salesGrowth >= 0 ? "up" : "down" as string },
            new { id = "2", label = "Taxa conversão", value = $"{conversionRate:F1}%", delta = "+0%", trend = "neutral" as string },
            new { id = "3", label = "Ticket médio", value = averageTicket.ToString("C"), delta = "+0%", trend = "neutral" as string },
            new { id = "4", label = "Retenção clientes", value = $"{customerRetention:F1}%", delta = "+0%", trend = "neutral" as string },
            new { id = "5", label = "Clientes ativos", value = activeCustomers.ToString(), delta = "+0%", trend = "neutral" as string },
            new { id = "6", label = "Estoque crítico", value = criticalStock.Length.ToString(), delta = criticalStock.Length > 0 ? "warning" : "ok", trend = criticalStock.Length > 0 ? "down" : "neutral" as string, tone = criticalStock.Length > 0 ? "warning" : "default" as string }
        };

        return Ok(new
        {
            role = "gerente",
            title = "Indicadores Gerenciais",
            subtitle = "Visão geral de performance operacional e financeira",
            kpis,
            overdueTrend,
            serviceOrdersByStage,
            overdueAccounts,
            serviceOrders,
            criticalStock
        });
    }
}
