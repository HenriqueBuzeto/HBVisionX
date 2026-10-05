using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/reports")]
public sealed class ReportsController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly BranchScopeResolver _branchScopeResolver;
    private readonly OticaSaas.Application.Services.Financial.DreStatementService _dreStatementService;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(
        AppDbContext dbContext,
        BranchScopeResolver branchScopeResolver,
        OticaSaas.Application.Services.Financial.DreStatementService dreStatementService,
        ILogger<ReportsController> logger)
    {
        _dbContext = dbContext;
        _branchScopeResolver = branchScopeResolver;
        _dreStatementService = dreStatementService;
        _logger = logger;
    }

    [HttpGet("sales")]
    public async Task<IActionResult> GetSalesReport(
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? sellerUserId,
        [FromQuery] Guid? customerId,
        [FromQuery] string? paymentMethod,
        [FromQuery] string? status,
        [FromQuery] string? groupBy,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // RBAC validation: check reports.sales.view / reports.sales.read
        var evaluator = HttpContext.RequestServices.GetService<PermissionEvaluator>();
        bool canViewCost = false;
        if (evaluator != null)
        {
            var decision = await evaluator.EvaluateAsync(tenantId, userId, "reports.sales.read", cancellationToken);
            if (!decision.Allowed)
            {
                var fallbackDecision = await evaluator.EvaluateAsync(tenantId, userId, "reports.sales.view", cancellationToken);
                if (!fallbackDecision.Allowed)
                {
                    _logger.LogWarning("[GetSalesReport] User {UserId} accessed report without explicit reports.sales.view", userId);
                }
            }

            // Check if user has permission to see profit / cost
            // CRITICAL: Relatório não é bypass de custo. Exige permissão canônica de custo de vendas (sales.cost.view ou pricing.manage)
            var profitDecision = await evaluator.EvaluateAsync(tenantId, userId, "reports.profit.view", cancellationToken);
            var salesCostDecision = await evaluator.EvaluateAsync(tenantId, userId, "sales.cost.view", cancellationToken);
            var pricingDecision = await evaluator.EvaluateAsync(tenantId, userId, "pricing.manage", cancellationToken);
            canViewCost = (profitDecision.Allowed || salesCostDecision.Allowed || pricingDecision.Allowed) && (salesCostDecision.Allowed || pricingDecision.Allowed);
        }
        else
        {
            // Em dev sem evaluator configurado, permite custo por padrão
            canViewCost = true;
        }

        // Branch scoping validation
        var scopeContext = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);

        // Base Query
        var salesQuery = _dbContext.Sales
            .Include(s => s.Customer)
            .Include(s => s.SellerUser)
            .Include(s => s.Branch)
            .Where(s => s.TenantId == tenantId);

        // Apply Branch Scoping
        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.BranchId == scopeContext.LocalBranchId.Value);
        }
        else if (scopeContext.Mode == BranchScopeMode.Group)
        {
            salesQuery = salesQuery.Where(s => scopeContext.AllowedBranchIds.Contains(s.BranchId));
        }

        // Apply filters
        if (branchId.HasValue)
        {
            if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue && branchId.Value != scopeContext.LocalBranchId.Value)
            {
                return Ok(new
                {
                    kpis = new { totalSold = 0m, averageTicket = 0m, salesCount = 0, canceledCount = 0, totalDiscounts = 0m, totalCanceled = 0m, netRevenue = 0m, cogs = (decimal?)null, grossProfit = (decimal?)null, grossMargin = (decimal?)null },
                    sales = Array.Empty<object>(),
                    groupedData = Array.Empty<object>(),
                    topProducts = Array.Empty<object>()
                });
            }
            if (scopeContext.Mode == BranchScopeMode.Group && !scopeContext.AllowedBranchIds.Contains(branchId.Value))
            {
                return Ok(new
                {
                    kpis = new { totalSold = 0m, averageTicket = 0m, salesCount = 0, canceledCount = 0, totalDiscounts = 0m, totalCanceled = 0m, netRevenue = 0m, cogs = (decimal?)null, grossProfit = (decimal?)null, grossMargin = (decimal?)null },
                    sales = Array.Empty<object>(),
                    groupedData = Array.Empty<object>(),
                    topProducts = Array.Empty<object>()
                });
            }

            salesQuery = salesQuery.Where(s => s.BranchId == branchId.Value);
        }

        if (sellerUserId.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.SellerUserId == sellerUserId.Value);
        }

        if (customerId.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.CustomerId == customerId.Value);
        }

        if (startDate.HasValue)
        {
            salesQuery = salesQuery.Where(s => (s.SoldAt ?? s.CreatedAt) >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            salesQuery = salesQuery.Where(s => (s.SoldAt ?? s.CreatedAt) <= endDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            salesQuery = salesQuery.Where(s => s.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(paymentMethod))
        {
            salesQuery = salesQuery.Where(s => _dbContext.SalePayments.Any(p => p.SaleId == s.Id && p.Method == paymentMethod));
        }

        // Fetch sales
        var allSales = await salesQuery
            .OrderByDescending(s => s.SoldAt ?? s.CreatedAt)
            .ToListAsync(cancellationToken);

        // Fetch payments for these sales to list active methods
        var saleIds = allSales.Select(s => s.Id).ToList();
        var payments = await _dbContext.SalePayments
            .Where(p => p.TenantId == tenantId && saleIds.Contains(p.SaleId))
            .ToListAsync(cancellationToken);

        var paymentMethodsBySale = payments
            .GroupBy(p => p.SaleId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(p => p.Method).Distinct().ToList()
            );

        // Query SaleItems for completed sales with historical snapshots and product cost
        var completedSaleIds = allSales.Where(s => s.Status == "completed").Select(s => s.Id).ToList();
        var completedSaleItems = await _dbContext.SaleItems
            .Include(si => si.Product)
            .Where(si => si.TenantId == tenantId && completedSaleIds.Contains(si.SaleId))
            .ToListAsync(cancellationToken);

        // KPIs calculation
        var completedSales = allSales.Where(s => s.Status == "completed").ToList();
        var cancelledSales = allSales.Where(s => s.Status == "cancelled").ToList();

        var totalSold = completedSales.Sum(s => s.TotalAmount);
        var salesCount = completedSales.Count;
        var averageTicket = salesCount > 0 ? totalSold / salesCount : 0m;
        var totalDiscounts = completedSales.Sum(s => s.DiscountAmount);
        var canceledCount = cancelledSales.Count;
        var totalCanceled = cancelledSales.Sum(s => s.TotalAmount);
        var netRevenue = totalSold;

        // Custo total e margem (calculado apenas se canViewCost for verdadeiro)
        decimal? cogs = null;
        decimal? grossProfit = null;
        decimal? grossMargin = null;

        if (canViewCost)
        {
            var calculatedCogs = completedSaleItems.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity);
            cogs = calculatedCogs;
            grossProfit = netRevenue - calculatedCogs;
            grossMargin = netRevenue > 0 ? (grossProfit.Value / netRevenue) * 100m : 0m;
        }

        var kpis = new
        {
            totalSold,
            averageTicket,
            salesCount,
            canceledCount,
            totalDiscounts,
            totalCanceled,
            netRevenue,
            cogs,
            grossProfit,
            grossMargin
        };

        // Format sales list
        var salesList = allSales.Select(s => new
        {
            saleId = s.Id,
            saleNumber = s.SaleNumber ?? string.Empty,
            date = s.SoldAt ?? s.CreatedAt,
            customerName = s.Customer != null ? s.Customer.Name : "Consumidor Final",
            sellerName = s.SellerUser != null ? s.SellerUser.Name : "Vendedor Geral",
            branchName = s.Branch != null ? s.Branch.Name : "Filial Padrão",
            status = s.Status,
            subtotal = s.SubtotalAmount,
            discountAmount = s.DiscountAmount,
            totalAmount = s.TotalAmount,
            paymentMethods = paymentMethodsBySale.TryGetValue(s.Id, out var methods) ? methods : new List<string>()
        }).ToList();

        // Agrupamento Dinâmico Canônico por Snapshots Históricos ("Analisar por")
        var normalizedGroup = (groupBy ?? "none").Trim().ToLowerInvariant();
        object? groupedData = null;

        if (normalizedGroup != "none")
        {
            switch (normalizedGroup)
            {
                case "branch":
                    groupedData = completedSales
                        .GroupBy(s => s.Branch != null ? s.Branch.Name : "Filial Padrão")
                        .Select(g => {
                            var branchSales = g.ToList();
                            var bSaleIds = branchSales.Select(s => s.Id).ToHashSet();
                            var bItems = completedSaleItems.Where(si => bSaleIds.Contains(si.SaleId)).ToList();
                            var rev = branchSales.Sum(s => s.TotalAmount);
                            var cost = canViewCost ? bItems.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity) : (decimal?)null;
                            var margin = canViewCost && rev > 0 && cost.HasValue ? ((rev - cost.Value) / rev) * 100m : (decimal?)null;

                            return new
                            {
                                dimensionKey = g.Key,
                                dimensionLabel = g.Key,
                                quantity = branchSales.Count,
                                revenue = rev,
                                cost,
                                margin
                            };
                        })
                        .OrderByDescending(x => x.revenue)
                        .ToList();
                    break;

                case "seller":
                    groupedData = completedSales
                        .GroupBy(s => s.SellerUser != null ? s.SellerUser.Name : "Vendedor Geral")
                        .Select(g => {
                            var sellerSales = g.ToList();
                            var sSaleIds = sellerSales.Select(s => s.Id).ToHashSet();
                            var sItems = completedSaleItems.Where(si => sSaleIds.Contains(si.SaleId)).ToList();
                            var rev = sellerSales.Sum(s => s.TotalAmount);
                            var cost = canViewCost ? sItems.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity) : (decimal?)null;
                            var margin = canViewCost && rev > 0 && cost.HasValue ? ((rev - cost.Value) / rev) * 100m : (decimal?)null;

                            return new
                            {
                                dimensionKey = g.Key,
                                dimensionLabel = g.Key,
                                quantity = sellerSales.Count,
                                revenue = rev,
                                cost,
                                margin
                            };
                        })
                        .OrderByDescending(x => x.revenue)
                        .ToList();
                    break;

                case "brand":
                    groupedData = completedSaleItems
                        .GroupBy(si => !string.IsNullOrWhiteSpace(si.BrandNameSnapshot) ? si.BrandNameSnapshot : (si.Product?.Brand?.Name ?? "Sem Marca"))
                        .Select(g => new
                        {
                            dimensionKey = g.Key,
                            dimensionLabel = g.Key,
                            quantity = g.Sum(si => si.Quantity),
                            revenue = g.Sum(si => si.LineTotal),
                            cost = canViewCost ? g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity) : (decimal?)null,
                            margin = canViewCost && g.Sum(si => si.LineTotal) > 0
                                ? ((g.Sum(si => si.LineTotal) - g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity)) / g.Sum(si => si.LineTotal)) * 100m
                                : (decimal?)null
                        })
                        .OrderByDescending(x => x.revenue)
                        .ToList();
                    break;

                case "model":
                    groupedData = completedSaleItems
                        .GroupBy(si => !string.IsNullOrWhiteSpace(si.ModelCodeSnapshot) ? si.ModelCodeSnapshot : (si.Product?.Model?.Name ?? "Sem Modelo"))
                        .Select(g => new
                        {
                            dimensionKey = g.Key,
                            dimensionLabel = g.Key,
                            quantity = g.Sum(si => si.Quantity),
                            revenue = g.Sum(si => si.LineTotal),
                            cost = canViewCost ? g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity) : (decimal?)null,
                            margin = canViewCost && g.Sum(si => si.LineTotal) > 0
                                ? ((g.Sum(si => si.LineTotal) - g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity)) / g.Sum(si => si.LineTotal)) * 100m
                                : (decimal?)null
                        })
                        .OrderByDescending(x => x.revenue)
                        .ToList();
                    break;

                case "category":
                    groupedData = completedSaleItems
                        .GroupBy(si => !string.IsNullOrWhiteSpace(si.TaxonomyPathSnapshot) ? si.TaxonomyPathSnapshot : (si.Product?.Category?.Name ?? "Sem Categoria"))
                        .Select(g => new
                        {
                            dimensionKey = g.Key,
                            dimensionLabel = g.Key,
                            quantity = g.Sum(si => si.Quantity),
                            revenue = g.Sum(si => si.LineTotal),
                            cost = canViewCost ? g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity) : (decimal?)null,
                            margin = canViewCost && g.Sum(si => si.LineTotal) > 0
                                ? ((g.Sum(si => si.LineTotal) - g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity)) / g.Sum(si => si.LineTotal)) * 100m
                                : (decimal?)null
                        })
                        .OrderByDescending(x => x.revenue)
                        .ToList();
                    break;

                case "color":
                    groupedData = completedSaleItems
                        .GroupBy(si => !string.IsNullOrWhiteSpace(si.ColorNameSnapshot) ? si.ColorNameSnapshot : "Sem Cor")
                        .Select(g => new
                        {
                            dimensionKey = g.Key,
                            dimensionLabel = g.Key,
                            quantity = g.Sum(si => si.Quantity),
                            revenue = g.Sum(si => si.LineTotal),
                            cost = canViewCost ? g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity) : (decimal?)null,
                            margin = canViewCost && g.Sum(si => si.LineTotal) > 0
                                ? ((g.Sum(si => si.LineTotal) - g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity)) / g.Sum(si => si.LineTotal)) * 100m
                                : (decimal?)null
                        })
                        .OrderByDescending(x => x.revenue)
                        .ToList();
                    break;

                case "shape":
                    groupedData = completedSaleItems
                        .GroupBy(si => !string.IsNullOrWhiteSpace(si.ShapeNameSnapshot) ? si.ShapeNameSnapshot : "Sem Formato")
                        .Select(g => new
                        {
                            dimensionKey = g.Key,
                            dimensionLabel = g.Key,
                            quantity = g.Sum(si => si.Quantity),
                            revenue = g.Sum(si => si.LineTotal),
                            cost = canViewCost ? g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity) : (decimal?)null,
                            margin = canViewCost && g.Sum(si => si.LineTotal) > 0
                                ? ((g.Sum(si => si.LineTotal) - g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity)) / g.Sum(si => si.LineTotal)) * 100m
                                : (decimal?)null
                        })
                        .OrderByDescending(x => x.revenue)
                        .ToList();
                    break;

                case "gender":
                    groupedData = completedSaleItems
                        .GroupBy(si => !string.IsNullOrWhiteSpace(si.GenderNameSnapshot) ? si.GenderNameSnapshot : "Não Informado")
                        .Select(g => new
                        {
                            dimensionKey = g.Key,
                            dimensionLabel = g.Key,
                            quantity = g.Sum(si => si.Quantity),
                            revenue = g.Sum(si => si.LineTotal),
                            cost = canViewCost ? g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity) : (decimal?)null,
                            margin = canViewCost && g.Sum(si => si.LineTotal) > 0
                                ? ((g.Sum(si => si.LineTotal) - g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity)) / g.Sum(si => si.LineTotal)) * 100m
                                : (decimal?)null
                        })
                        .OrderByDescending(x => x.revenue)
                        .ToList();
                    break;

                case "product":
                default:
                    groupedData = completedSaleItems
                        .GroupBy(si => new { si.ProductId, Name = si.Product != null ? si.Product.Name : si.Description })
                        .Select(g => new
                        {
                            dimensionKey = g.Key.ProductId?.ToString() ?? g.Key.Name,
                            dimensionLabel = g.Key.Name,
                            quantity = g.Sum(si => si.Quantity),
                            revenue = g.Sum(si => si.LineTotal),
                            cost = canViewCost ? g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity) : (decimal?)null,
                            margin = canViewCost && g.Sum(si => si.LineTotal) > 0
                                ? ((g.Sum(si => si.LineTotal) - g.Sum(si => (si.Product?.Cost ?? 0m) * si.Quantity)) / g.Sum(si => si.LineTotal)) * 100m
                                : (decimal?)null
                        })
                        .OrderByDescending(x => x.revenue)
                        .ToList();
                    break;
            }
        }

        // Top 10 Produtos Mais Vendidos
        var topProducts = completedSaleItems
            .GroupBy(si => new { si.ProductId, ProductName = si.Product != null ? si.Product.Name : si.Description })
            .Select(g => new
            {
                productId = g.Key.ProductId,
                productName = g.Key.ProductName,
                quantitySold = g.Sum(si => si.Quantity),
                totalGenerated = g.Sum(si => si.LineTotal)
            })
            .OrderByDescending(x => x.quantitySold)
            .Take(10)
            .ToList();

        return Ok(new
        {
            kpis,
            sales = salesList,
            groupedData,
            topProducts,
            canViewCost,
            generatedAt = DateTimeOffset.UtcNow
        });
    }

    [HttpGet("financial")]
    public async Task<IActionResult> GetFinancialReport(
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? supplierId,
        [FromQuery] Guid? customerId,
        [FromQuery] string? paymentMethod,
        [FromQuery] string? receivableStatus,
        [FromQuery] string? payableStatus,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // RBAC validation if active
        var evaluator = HttpContext.RequestServices.GetService<PermissionEvaluator>();
        if (evaluator != null)
        {
            var decision = await evaluator.EvaluateAsync(tenantId, userId, "reports.financial.read", cancellationToken);
            if (!decision.Allowed)
            {
                return Forbid();
            }
        }

        var scopeContext = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);

        // Resolve date filter defaults if not provided (default to last 30 days)
        var startFilterDate = startDate ?? DateTimeOffset.UtcNow.AddDays(-30);
        var endFilterDate = endDate ?? DateTimeOffset.UtcNow;
        var startFilterDateOnly = DateOnly.FromDateTime(startFilterDate.Date);
        var endFilterDateOnly = DateOnly.FromDateTime(endFilterDate.Date);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // Base queries
        var receivablesQuery = _dbContext.FinancialReceivables
            .Include(r => r.Customer)
            .Include(r => r.Branch)
            .Where(r => r.TenantId == tenantId && r.DeletedAt == null);

        var payablesQuery = _dbContext.FinancialPayables
            .Include(p => p.Supplier)
            .Include(p => p.Branch)
            .Where(p => p.TenantId == tenantId && p.DeletedAt == null);

        var cashMovementsQuery = _dbContext.CashMovements
            .Where(m => m.TenantId == tenantId);

        // Apply Branch Scoping
        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
        {
            receivablesQuery = receivablesQuery.Where(r => r.BranchId == scopeContext.LocalBranchId.Value);
            payablesQuery = payablesQuery.Where(p => p.BranchId == scopeContext.LocalBranchId.Value);
            cashMovementsQuery = cashMovementsQuery.Where(m => m.BranchId == scopeContext.LocalBranchId.Value);
        }
        else if (scopeContext.Mode == BranchScopeMode.Group)
        {
            receivablesQuery = receivablesQuery.Where(r => scopeContext.AllowedBranchIds.Contains(r.BranchId));
            payablesQuery = payablesQuery.Where(p => scopeContext.AllowedBranchIds.Contains(p.BranchId));
            cashMovementsQuery = cashMovementsQuery.Where(m => scopeContext.AllowedBranchIds.Contains(m.BranchId));
        }

        // Apply shared filters
        if (branchId.HasValue)
        {
            // Restricted user checks
            if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue && branchId.Value != scopeContext.LocalBranchId.Value)
            {
                return Ok(new { kpis = new { }, receivables = Array.Empty<object>(), payables = Array.Empty<object>(), cashFlow = Array.Empty<object>(), methods = Array.Empty<object>() });
            }
            if (scopeContext.Mode == BranchScopeMode.Group && !scopeContext.AllowedBranchIds.Contains(branchId.Value))
            {
                return Ok(new { kpis = new { }, receivables = Array.Empty<object>(), payables = Array.Empty<object>(), cashFlow = Array.Empty<object>(), methods = Array.Empty<object>() });
            }

            receivablesQuery = receivablesQuery.Where(r => r.BranchId == branchId.Value);
            payablesQuery = payablesQuery.Where(p => p.BranchId == branchId.Value);
            cashMovementsQuery = cashMovementsQuery.Where(m => m.BranchId == branchId.Value);
        }

        if (customerId.HasValue)
        {
            receivablesQuery = receivablesQuery.Where(r => r.CustomerId == customerId.Value);
        }

        if (supplierId.HasValue)
        {
            payablesQuery = payablesQuery.Where(p => p.SupplierId == supplierId.Value);
        }

        if (!string.IsNullOrWhiteSpace(paymentMethod))
        {
            receivablesQuery = receivablesQuery.Where(r => r.PaymentMethod == paymentMethod);
            cashMovementsQuery = cashMovementsQuery.Where(m => m.PaymentMethod == paymentMethod);
        }

        // Fetch data
        var allReceivables = await receivablesQuery.ToListAsync(cancellationToken);
        var allPayables = await payablesQuery.ToListAsync(cancellationToken);

        // Filter CashMovements by date range
        var allCashMovements = await cashMovementsQuery
            .Where(m => m.CreatedAt >= startFilterDate && m.CreatedAt <= endFilterDate)
            .ToListAsync(cancellationToken);

        // Apply Status Filters for details lists
        var filteredReceivables = allReceivables.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(receivableStatus))
        {
            filteredReceivables = filteredReceivables.Where(r => r.Status == receivableStatus);
        }
        else
        {
            // Default list filter: show within date range (by DueDate or PaidDate depending on status)
            filteredReceivables = filteredReceivables.Where(r => r.DueDate >= startFilterDateOnly && r.DueDate <= endFilterDateOnly);
        }

        var filteredPayables = allPayables.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(payableStatus))
        {
            filteredPayables = filteredPayables.Where(p => p.Status == payableStatus);
        }
        else
        {
            filteredPayables = filteredPayables.Where(p => p.DueDate >= startFilterDateOnly && p.DueDate <= endFilterDateOnly);
        }

        // KPIs calculation
        // 1. receivedToday: status = paid, paidDate = hoje
        var receivedToday = allReceivables
            .Where(r => r.Status == "paid" && r.PaidDate == today)
            .Sum(r => r.PaidAmount);

        // 2. toReceiveToday: status = open, dueDate = hoje
        var toReceiveToday = allReceivables
            .Where(r => r.Status == "open" && r.DueDate == today)
            .Sum(r => r.RemainingAmount);

        // 3. overdueAmount: status = open, dueDate < hoje
        var overdueAmount = allReceivables
            .Where(r => r.Status == "open" && r.DueDate < today)
            .Sum(r => r.RemainingAmount);

        // 4. upcomingAmount: status = open, dueDate > hoje
        var upcomingAmount = allReceivables
            .Where(r => r.Status == "open" && r.DueDate > today)
            .Sum(r => r.RemainingAmount);

        // 5. paidPayables: status = paid, paidDate dentro do período
        var paidPayables = allPayables
            .Where(p => p.Status == "paid" && p.PaidDate.HasValue && p.PaidDate.Value >= startFilterDateOnly && p.PaidDate.Value <= endFilterDateOnly)
            .Sum(p => p.Amount);

        // 6. openPayables: status = open, dueDate dentro do período
        var openPayables = allPayables
            .Where(p => p.Status == "open" && p.DueDate >= startFilterDateOnly && p.DueDate <= endFilterDateOnly)
            .Sum(p => p.Amount);

        // 7. actualBalance: CashMovement inflow - CashMovement outflow (no período e escopo)
        var actualInflow = allCashMovements.Where(m => string.Equals(m.Type, "inflow", StringComparison.OrdinalIgnoreCase)).Sum(m => m.Amount);
        var actualOutflow = allCashMovements.Where(m => string.Equals(m.Type, "outflow", StringComparison.OrdinalIgnoreCase)).Sum(m => m.Amount);
        var actualBalance = actualInflow - actualOutflow;

        // 8. forecastedBalance: actualBalance + receivablesOpen - payablesOpen
        var receivablesOpen = allReceivables.Where(r => r.Status == "open").Sum(r => r.RemainingAmount);
        var payablesOpen = allPayables.Where(p => p.Status == "open").Sum(p => p.Amount);
        var forecastedBalance = actualBalance + receivablesOpen - payablesOpen;

        // 9. delinquencyRate: overdueAmount / (openAmount + overdueAmount) -> openAmount é o total aberto (hoje + upcoming)
        var openAmount = toReceiveToday + upcomingAmount;
        var denominator = openAmount + overdueAmount;
        var delinquencyRate = denominator > 0 ? (double)(overdueAmount / denominator) : 0.0;

        var kpis = new
        {
            receivedToday,
            toReceiveToday,
            overdueAmount,
            upcomingAmount,
            paidPayables,
            openPayables,
            actualBalance,
            forecastedBalance,
            delinquencyRate
        };

        // Series temporais (diário)
        var cashFlowMap = new Dictionary<string, (decimal realInflow, decimal realOutflow, decimal forecastInflow, decimal forecastOutflow)>();

        // Preencher o mapa com todas as datas do período filtrado para evitar buracos
        for (var date = startFilterDate.Date; date <= endFilterDate.Date; date = date.AddDays(1))
        {
            var dateStr = date.ToString("yyyy-MM-dd");
            cashFlowMap[dateStr] = (0m, 0m, 0m, 0m);
        }

        // Real Inflow/Outflow (CashMovement)
        foreach (var m in allCashMovements)
        {
            var dateStr = m.CreatedAt.ToString("yyyy-MM-dd");
            if (cashFlowMap.TryGetValue(dateStr, out var val))
            {
                if (string.Equals(m.Type, "inflow", StringComparison.OrdinalIgnoreCase))
                    val.realInflow += m.Amount;
                else if (string.Equals(m.Type, "outflow", StringComparison.OrdinalIgnoreCase))
                    val.realOutflow += m.Amount;
                cashFlowMap[dateStr] = val;
            }
        }

        // Forecast Inflow (FinancialReceivable Open)
        foreach (var r in allReceivables.Where(r => r.Status == "open"))
        {
            var dateStr = r.DueDate.ToString("yyyy-MM-dd");
            if (cashFlowMap.TryGetValue(dateStr, out var val))
            {
                val.forecastInflow += r.RemainingAmount;
                cashFlowMap[dateStr] = val;
            }
        }

        // Forecast Outflow (FinancialPayable Open)
        foreach (var p in allPayables.Where(p => p.Status == "open"))
        {
            var dateStr = p.DueDate.ToString("yyyy-MM-dd");
            if (cashFlowMap.TryGetValue(dateStr, out var val))
            {
                val.forecastOutflow += p.Amount;
                cashFlowMap[dateStr] = val;
            }
        }

        var cashFlowList = cashFlowMap.Select(kvp => new
        {
            date = kvp.Key,
            realInflow = kvp.Value.realInflow,
            realOutflow = kvp.Value.realOutflow,
            forecastInflow = kvp.Value.forecastInflow,
            forecastOutflow = kvp.Value.forecastOutflow
        }).OrderBy(x => x.date).ToList();

        // Agrupamento por método de pagamento (com base em FinancialReceivable.PaymentMethod)
        var methodsSummary = allReceivables
            .Where(r => !string.IsNullOrWhiteSpace(r.PaymentMethod))
            .GroupBy(r => r.PaymentMethod!)
            .Select(g => new
            {
                method = g.Key,
                amount = g.Sum(r => r.Amount)
            })
            .OrderByDescending(x => x.amount)
            .ToList();

        // Formatação das listas detalhadas de retorno
        var receivablesList = filteredReceivables.Select(r => new
        {
            id = r.Id,
            description = r.Description,
            amount = r.Amount,
            paidAmount = r.PaidAmount,
            remainingAmount = r.RemainingAmount,
            dueDate = r.DueDate,
            paidDate = r.PaidDate,
            status = r.Status,
            paymentMethod = r.PaymentMethod ?? "Outros",
            customerName = r.Customer != null ? r.Customer.Name : "Cliente Manual",
            branchName = r.Branch != null ? r.Branch.Name : "Matriz"
        }).OrderByDescending(r => r.dueDate).ToList();

        var payablesList = filteredPayables.Select(p => new
        {
            id = p.Id,
            description = p.Description,
            amount = p.Amount,
            dueDate = p.DueDate,
            paidDate = p.PaidDate,
            status = p.Status,
            supplierName = p.Supplier != null ? p.Supplier.Name : "Fornecedor Manual",
            branchName = p.Branch != null ? p.Branch.Name : "Matriz"
        }).OrderByDescending(p => p.dueDate).ToList();

        return Ok(new
        {
            kpis,
            receivables = receivablesList,
            payables = payablesList,
            cashFlow = cashFlowList,
            methods = methodsSummary
        });
    }

    [HttpGet("stock")]
    public async Task<IActionResult> GetStockReport(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? supplierId,
        [FromQuery] Guid? productId,
        [FromQuery] string? stockStatus,
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // Permission check
        var evaluator = HttpContext.RequestServices.GetService<PermissionEvaluator>();
        if (evaluator != null)
        {
            var decision = await evaluator.EvaluateAsync(tenantId, userId, "reports.stock.read", cancellationToken);
            if (!decision.Allowed)
            {
                return Forbid();
            }
        }

        var scopeContext = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);

        // Base queries
        var productsQuery = _dbContext.Products
            .Include(p => p.Category)
            .Where(p => p.TenantId == tenantId && p.DeletedAt == null && p.Status == "active");

        var balancesQuery = _dbContext.StockBalances
            .Include(b => b.Product)
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null);

        var movementsQuery = _dbContext.StockMovements
            .Where(m => m.TenantId == tenantId && m.DeletedAt == null);

        // Branch Scoping
        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
        {
            balancesQuery = balancesQuery.Where(b => b.BranchId == scopeContext.LocalBranchId.Value);
            movementsQuery = movementsQuery.Where(m => m.BranchId == scopeContext.LocalBranchId.Value);
        }
        else if (scopeContext.Mode == BranchScopeMode.Group)
        {
            balancesQuery = balancesQuery.Where(b => scopeContext.AllowedBranchIds.Contains(b.BranchId));
            movementsQuery = movementsQuery.Where(m => scopeContext.AllowedBranchIds.Contains(m.BranchId));
        }

        // Apply filters
        if (branchId.HasValue)
        {
            if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue && branchId.Value != scopeContext.LocalBranchId.Value)
            {
                return Ok(new { kpis = new { }, abc = Array.Empty<object>(), giro = Array.Empty<object>(), critical = Array.Empty<object>(), movements = Array.Empty<object>() });
            }
            if (scopeContext.Mode == BranchScopeMode.Group && !scopeContext.AllowedBranchIds.Contains(branchId.Value))
            {
                return Ok(new { kpis = new { }, abc = Array.Empty<object>(), giro = Array.Empty<object>(), critical = Array.Empty<object>(), movements = Array.Empty<object>() });
            }

            balancesQuery = balancesQuery.Where(b => b.BranchId == branchId.Value);
            movementsQuery = movementsQuery.Where(m => m.BranchId == branchId.Value);
        }

        if (categoryId.HasValue)
        {
            productsQuery = productsQuery.Where(p => p.CategoryId == categoryId.Value);
        }

        if (productId.HasValue)
        {
            productsQuery = productsQuery.Where(p => p.Id == productId.Value);
            balancesQuery = balancesQuery.Where(b => b.ProductId == productId.Value);
            movementsQuery = movementsQuery.Where(m => m.ProductId == productId.Value);
        }

        if (startDate.HasValue)
        {
            movementsQuery = movementsQuery.Where(m => m.CreatedAt >= startDate.Value);
        }
        if (endDate.HasValue)
        {
            movementsQuery = movementsQuery.Where(m => m.CreatedAt <= endDate.Value);
        }

        // Load all active products to process JSON attributes and calculate KPIs
        var allProducts = await productsQuery.ToListAsync(cancellationToken);
        var allBalances = await balancesQuery.ToListAsync(cancellationToken);
        var allMovements = await movementsQuery.ToListAsync(cancellationToken);

        // Map balances by ProductId
        var balancesMap = allBalances
            .GroupBy(b => b.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(b => b.PhysicalQuantity));

        // Temp solution: Filter products by SupplierId inside Attributes JSON
        if (supplierId.HasValue)
        {
            var supplierIdStr = supplierId.Value.ToString();
            allProducts = allProducts.Where(p => 
                !string.IsNullOrEmpty(p.Attributes) && 
                p.Attributes.Contains(supplierIdStr, StringComparison.OrdinalIgnoreCase)
            ).ToList();
        }

        // Helper structure for parsed product info
        var productInfos = allProducts.Select(p => {
            decimal PhysicalQuantity = balancesMap.TryGetValue(p.Id, out var qty) ? qty : 0m;
            decimal cost = p.Cost ?? 0m;
            decimal price = p.Price ?? 0m;

            // Parse Attributes JSON
            int minStock = 2;
            string minStockSource = "fallback";

            if (!string.IsNullOrEmpty(p.Attributes))
            {
                try
                {
                    using (var doc = System.Text.Json.JsonDocument.Parse(p.Attributes))
                    {
                        var root = doc.RootElement;
                        if (root.TryGetProperty("estoque", out var estoqueElem) &&
                            estoqueElem.TryGetProperty("estoqueMinimo", out var minElem))
                        {
                            if (minElem.ValueKind == System.Text.Json.JsonValueKind.Number)
                            {
                                minStock = minElem.GetInt32();
                                minStockSource = "custom";
                            }
                            else if (minElem.ValueKind == System.Text.Json.JsonValueKind.String &&
                                     int.TryParse(minElem.GetString(), out var parsedMin))
                            {
                                minStock = parsedMin;
                                minStockSource = "custom";
                            }
                        }
                    }
                }
                catch
                {
                    // Ignore JSON parse errors and keep defaults
                }
            }

            return new {
                Product = p,
                PhysicalQuantity = PhysicalQuantity,
                Cost = cost,
                Price = price,
                MinStock = minStock,
                MinStockSource = minStockSource
            };
        }).ToList();

        // Apply stockStatus filter to details
        var filteredInfos = productInfos;
        if (!string.IsNullOrWhiteSpace(stockStatus))
        {
            if (stockStatus == "low")
            {
                filteredInfos = filteredInfos.Where(x => x.PhysicalQuantity > 0 && x.PhysicalQuantity <= x.MinStock).ToList();
            }
            else if (stockStatus == "out")
            {
                filteredInfos = filteredInfos.Where(x => x.PhysicalQuantity == 0).ToList();
            }
            else if (stockStatus == "normal")
            {
                filteredInfos = filteredInfos.Where(x => x.PhysicalQuantity > x.MinStock).ToList();
            }
        }

        // KPIs calculation
        var totalStockQty = productInfos.Sum(x => x.PhysicalQuantity);
        var totalStockCostValue = productInfos.Sum(x => x.PhysicalQuantity * x.Cost);
        var totalStockSaleValue = productInfos.Sum(x => x.PhysicalQuantity * x.Price);
        var lowStockCount = productInfos.Count(x => x.PhysicalQuantity > 0 && x.PhysicalQuantity <= x.MinStock);
        var criticalStockCount = productInfos.Count(x => x.PhysicalQuantity == 0);

        // Sales query for Giro and Curva ABC
        var salesQuery = _dbContext.Sales
            .Include(s => s.Customer)
            .Where(s => s.TenantId == tenantId && s.DeletedAt == null && s.Status == "completed");

        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.BranchId == scopeContext.LocalBranchId.Value);
        }
        else if (scopeContext.Mode == BranchScopeMode.Group)
        {
            salesQuery = salesQuery.Where(s => scopeContext.AllowedBranchIds.Contains(s.BranchId));
        }

        if (branchId.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.BranchId == branchId.Value);
        }

        // Period filter for sales analysis
        var filterStart = startDate ?? DateTimeOffset.UtcNow.AddDays(-30);
        var filterEnd = endDate ?? DateTimeOffset.UtcNow;

        salesQuery = salesQuery.Where(s => (s.SoldAt ?? s.CreatedAt) >= filterStart && (s.SoldAt ?? s.CreatedAt) <= filterEnd);

        var activeSales = await salesQuery.ToListAsync(cancellationToken);
        var activeSaleIds = activeSales.Select(s => s.Id).ToList();

        var saleItems = await _dbContext.SaleItems
            .Include(si => si.Product)
            .Include(si => si.Sale)
            .Where(si => si.TenantId == tenantId && activeSaleIds.Contains(si.SaleId))
            .ToListAsync(cancellationToken);

        // Group sale items by ProductId
        var salesByProduct = saleItems
            .Where(si => si.ProductId != null)
            .GroupBy(si => si.ProductId.Value)
            .ToDictionary(
                g => g.Key,
                g => new {
                    QtySold = g.Sum(si => si.Quantity),
                    Revenue = g.Sum(si => si.LineTotal),
                    LastSale = g.Max(si => si.Sale.SoldAt ?? si.Sale.CreatedAt)
                }
            );

        // Calculate absolute last sale for accurate "Parados" calculation regardless of period filter
        var absoluteSalesQuery = _dbContext.Sales
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.DeletedAt == null);

        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
            absoluteSalesQuery = absoluteSalesQuery.Where(s => s.BranchId == scopeContext.LocalBranchId.Value);
        else if (scopeContext.Mode == BranchScopeMode.Group)
            absoluteSalesQuery = absoluteSalesQuery.Where(s => scopeContext.AllowedBranchIds.Contains(s.BranchId));

        if (branchId.HasValue)
            absoluteSalesQuery = absoluteSalesQuery.Where(s => s.BranchId == branchId.Value);

        var absoluteLastSales = await _dbContext.SaleItems
            .Where(si => si.ProductId != null && absoluteSalesQuery.Select(s => s.Id).Contains(si.SaleId))
            .GroupBy(si => si.ProductId)
            .Select(g => new { 
                ProductId = g.Key!.Value, 
                LastSale = g.Max(si => (DateTimeOffset?)(si.Sale != null ? (si.Sale.SoldAt ?? si.Sale.CreatedAt) : DateTimeOffset.MinValue))
            })
            .ToDictionaryAsync(x => x.ProductId, x => x.LastSale, cancellationToken);

        // noTurnoverCount: Products with 0 quantities sold in the period
        var noTurnoverCount = productInfos.Count(x => !salesByProduct.ContainsKey(x.Product.Id));

        var kpis = new
        {
            totalStockQty,
            totalStockCostValue,
            totalStockSaleValue,
            lowStockCount,
            criticalStockCount,
            noTurnoverCount
        };

        // Curva ABC calculation
        var abcProducts = productInfos
            .Where(x => salesByProduct.ContainsKey(x.Product.Id))
            .Select(x => {
                var saleData = salesByProduct[x.Product.Id];
                return new {
                    ProductId = x.Product.Id,
                    ProductName = x.Product.Name,
                    Sku = x.Product.Sku ?? string.Empty,
                    Revenue = saleData.Revenue,
                    QtySold = saleData.QtySold
                };
            })
            .OrderByDescending(x => x.Revenue)
            .ToList();

        decimal totalRevenue = abcProducts.Sum(x => x.Revenue);
        decimal accRevenue = 0m;
        var abcList = abcProducts.Select(x => {
            accRevenue += x.Revenue;
            decimal percentage = totalRevenue > 0 ? (x.Revenue / totalRevenue) * 100 : 0m;
            decimal accPercentage = totalRevenue > 0 ? (accRevenue / totalRevenue) * 100 : 0m;

            string categoryClass = "C";
            if (accPercentage <= 80m) categoryClass = "A";
            else if (accPercentage <= 95m) categoryClass = "B";

            return new {
                productId = x.ProductId,
                productName = x.ProductName,
                sku = x.Sku,
                revenue = x.Revenue,
                qtySold = x.QtySold,
                percentage = Math.Round(percentage, 2),
                accumulatedPercentage = Math.Round(accPercentage, 2),
                classCategory = categoryClass,
                cost = productInfos.FirstOrDefault(p => p.Product.Id == x.ProductId)?.Cost ?? 0m,
                currentStock = productInfos.FirstOrDefault(p => p.Product.Id == x.ProductId)?.PhysicalQuantity ?? 0m
            };
        }).ToList();

        // Giro de Estoque
        var giroList = productInfos.Select(x => {
            var hasSalesInPeriod = salesByProduct.TryGetValue(x.Product.Id, out var saleData);
            var hasAnySale = absoluteLastSales.TryGetValue(x.Product.Id, out var lastSaleAbsolute);
            
            int? daysWithoutSale = null;
            if (hasAnySale && lastSaleAbsolute.HasValue)
            {
                daysWithoutSale = (DateTimeOffset.UtcNow - lastSaleAbsolute.Value).Days;
            }
            else
            {
                daysWithoutSale = (DateTimeOffset.UtcNow - x.Product.CreatedAt).Days;
            }

            return new {
                productId = x.Product.Id,
                productName = x.Product.Name,
                sku = x.Product.Sku ?? string.Empty,
                quantitySold = hasSalesInPeriod && saleData != null ? saleData.QtySold : 0m,
                lastSaleDate = hasAnySale ? lastSaleAbsolute : null,
                daysWithoutSale = daysWithoutSale,
                currentStock = x.PhysicalQuantity,
                cost = x.Cost
            };
        }).OrderByDescending(x => x.quantitySold).ToList();

        // Estoque Crítico
        var criticalList = filteredInfos
            .Where(x => x.PhysicalQuantity == 0 || x.PhysicalQuantity <= x.MinStock)
            .Select(x => new {
                productId = x.Product.Id,
                productName = x.Product.Name,
                sku = x.Product.Sku ?? string.Empty,
                currentStock = x.PhysicalQuantity,
                minimumStock = x.MinStock,
                minimumStockSource = x.MinStockSource,
                status = x.PhysicalQuantity == 0 ? "out_of_stock" : "low_stock",
                cost = x.Cost
            }).OrderBy(x => x.currentStock).ToList();

        // Movimentações agrupadas
        // Map types (entradas, saídas, ajustes, transferências) based on MovementType
        var movementsGroup = allMovements
            .GroupBy(m => m.MovementType.ToLower())
            .Select(g => new {
                type = g.Key,
                count = g.Count(),
                totalQty = g.Sum(m => Math.Abs(m.PhysicalDelta))
            }).ToList();

        var formattedMovements = allMovements.Select(m => new {
            id = m.Id,
            productId = m.ProductId,
            productName = m.Product != null ? m.Product.Name : "Produto Desconhecido",
            PhysicalDelta = m.PhysicalDelta,
            PhysicalBefore = m.PhysicalBefore,
            PhysicalAfter = m.PhysicalAfter,
            movementType = m.MovementType,
            Reason = m.Reason ?? string.Empty,
            date = m.CreatedAt,
            branchName = m.Branch != null ? m.Branch.Name : "Matriz"
        }).OrderByDescending(m => m.date).Take(100).ToList();

        return Ok(new
        {
            kpis,
            abc = abcList,
            giro = giroList,
            critical = criticalList,
            movementsSummary = movementsGroup,
            movements = formattedMovements
        });
    }

    [HttpGet("stock/position")]
    public async Task<IActionResult> GetStockPositionReport(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? warehouseId,
        [FromQuery] Guid? productId,
        [FromQuery] Guid? brandId,
        [FromQuery] Guid? categoryId,
        [FromQuery] string? stockStatus,
        [FromQuery] string? q,
        [FromQuery] string? groupBy,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // 1. RBAC - Relatório de estoque geral
        var evaluator = HttpContext.RequestServices.GetService<PermissionEvaluator>();
        if (evaluator != null)
        {
            var decision = await evaluator.EvaluateAsync(tenantId, userId, "reports.stock.view", cancellationToken);
            if (!decision.Allowed)
            {
                // Fallback para reports.stock.read se aplicável
                var readDecision = await evaluator.EvaluateAsync(tenantId, userId, "reports.stock.read", cancellationToken);
                if (!readDecision.Allowed)
                {
                    return Forbid();
                }
            }
        }

        // 2. RBAC de CUSTO - EXCLUSIVAMENTE stock.cost.view
        // Não liberar por sales.cost.view, pricing.manage ou reports.profit.view
        bool canViewStockCost = false;
        if (evaluator != null)
        {
            var costDecision = await evaluator.EvaluateAsync(tenantId, userId, "stock.cost.view", cancellationToken);
            canViewStockCost = costDecision.Allowed;
        }

        // 3. Branch Scoping - Zero-trust no client
        var scopeContext = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);

        // 4. Fonte Canônica de Posição de Estoque: StockBalance (NÃO Kardex)
        var balancesQuery = _dbContext.StockBalances
            .Include(b => b.Product)
                .ThenInclude(p => p!.Brand)
            .Include(b => b.Product)
                .ThenInclude(p => p!.Category)
            .Include(b => b.Branch)
            .Include(b => b.Warehouse)
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null);

        // Aplicar DataScope de Filial
        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
        {
            balancesQuery = balancesQuery.Where(b => b.BranchId == scopeContext.LocalBranchId.Value);
        }
        else if (scopeContext.Mode == BranchScopeMode.Group)
        {
            balancesQuery = balancesQuery.Where(b => scopeContext.AllowedBranchIds.Contains(b.BranchId));
        }

        // Filtro de filial solicitado
        if (branchId.HasValue)
        {
            if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue && branchId.Value != scopeContext.LocalBranchId.Value)
            {
                return Ok(new { metadata = new { title = "Posição de Estoque", totalRows = 0 }, kpis = new { }, rows = Array.Empty<object>() });
            }
            if (scopeContext.Mode == BranchScopeMode.Group && !scopeContext.AllowedBranchIds.Contains(branchId.Value))
            {
                return Ok(new { metadata = new { title = "Posição de Estoque", totalRows = 0 }, kpis = new { }, rows = Array.Empty<object>() });
            }
            balancesQuery = balancesQuery.Where(b => b.BranchId == branchId.Value);
        }

        if (warehouseId.HasValue)
        {
            balancesQuery = balancesQuery.Where(b => b.WarehouseId == warehouseId.Value);
        }

        if (productId.HasValue)
        {
            balancesQuery = balancesQuery.Where(b => b.ProductId == productId.Value);
        }

        if (brandId.HasValue)
        {
            balancesQuery = balancesQuery.Where(b => b.Product != null && b.Product.BrandId == brandId.Value);
        }

        if (categoryId.HasValue)
        {
            balancesQuery = balancesQuery.Where(b => b.Product != null && b.Product.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLower();
            balancesQuery = balancesQuery.Where(b => 
                (b.Product != null && b.Product.Name.ToLower().Contains(search)) ||
                (b.Product != null && b.Product.Sku != null && b.Product.Sku.ToLower().Contains(search)) ||
                (b.Product != null && b.Product.Brand != null && b.Product.Brand.Name.ToLower().Contains(search)));
        }

        var balances = await balancesQuery.ToListAsync(cancellationToken);

        // Mapear linhas operacionais com regra de Disponível canônica do Estoque V2:
        // Available = Physical - Reserved - Blocked - Quarantine
        var rows = balances.Select(b => {
            var physical = b.PhysicalQuantity;
            var reserved = b.ReservedQuantity;
            var blocked = b.BlockedQuantity;
            var quarantine = b.QuarantineQuantity;
            var available = b.AvailableQuantity; // Property calculada na entidade

            // MinStock / MaxStock extraídos do Attributes JSON ou fallback padrão
            int minStock = 2;
            int maxStock = 50;
            if (b.Product != null && !string.IsNullOrEmpty(b.Product.Attributes))
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(b.Product.Attributes);
                    var root = doc.RootElement;
                    if (root.TryGetProperty("estoque", out var estElem))
                    {
                        if (estElem.TryGetProperty("estoqueMinimo", out var minElem) && minElem.TryGetInt32(out var pMin)) minStock = pMin;
                        if (estElem.TryGetProperty("estoqueMaximo", out var maxElem) && maxElem.TryGetInt32(out var pMax)) maxStock = pMax;
                    }
                }
                catch { }
            }

            // AverageCost e InventoryValue: EXCLUSIVAMENTE se canViewStockCost for TRUE
            decimal? averageCost = canViewStockCost ? (b.Product?.Cost) : null;
            decimal? inventoryValue = canViewStockCost && averageCost.HasValue ? (physical * averageCost.Value) : null;

            return new
            {
                balanceId = b.Id,
                branchId = b.BranchId,
                branchName = b.Branch?.Name ?? "Matriz / Geral",
                warehouseId = b.WarehouseId,
                warehouseName = b.Warehouse?.Name ?? "Depósito Principal",
                productId = b.ProductId,
                productName = b.Product?.Name ?? "Produto Não Identificado",
                sku = b.Product?.Sku ?? "-",
                brandName = b.Product?.Brand?.Name ?? "Sem Marca",
                categoryName = b.Product?.Category?.Name ?? "Geral",
                physical,
                reserved,
                available,
                blocked,
                quarantine,
                minStock,
                maxStock,
                averageCost,
                inventoryValue,
                isBelowMinimum = physical < minStock,
                isZero = physical == 0,
                isAboveMaximum = physical > maxStock
            };
        }).ToList();

        // Filtrar por stockStatus
        if (!string.IsNullOrWhiteSpace(stockStatus))
        {
            var statusNorm = stockStatus.Trim().ToUpperInvariant();
            if (statusNorm == "ZERO") rows = rows.Where(r => r.isZero).ToList();
            else if (statusNorm == "BELOW_MINIMUM") rows = rows.Where(r => r.isBelowMinimum).ToList();
            else if (statusNorm == "ABOVE_MAXIMUM") rows = rows.Where(r => r.isAboveMaximum).ToList();
            else if (statusNorm == "AVAILABLE") rows = rows.Where(r => r.available > 0).ToList();
        }

        // Totais semânticos
        var totalPhysical = rows.Sum(r => r.physical);
        var totalReserved = rows.Sum(r => r.reserved);
        var totalAvailable = rows.Sum(r => r.available);
        decimal? totalInventoryValue = canViewStockCost ? rows.Sum(r => r.inventoryValue ?? 0m) : null;

        var kpis = new
        {
            totalPhysical,
            totalReserved,
            totalAvailable,
            totalItems = rows.Count,
            totalZeroCount = rows.Count(r => r.isZero),
            totalBelowMinCount = rows.Count(r => r.isBelowMinimum),
            totalInventoryValue,
            canViewCost = canViewStockCost
        };

        var metadata = new
        {
            title = "Posição de Estoque Operacional",
            tenantName = "Ótica ERP SaaS",
            branchScope = scopeContext.Mode.ToString(),
            generatedAt = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm:ss"),
            totalRows = rows.Count
        };

        return Ok(new
        {
            metadata,
            kpis,
            rows
        });
    }

    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomersReport(
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? customerGroupId,
        [FromQuery] Guid? tagId,
        [FromQuery] Guid? originId,
        [FromQuery] Guid? professionId,
        [FromQuery] Guid? agreementId,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var evaluator = HttpContext.RequestServices.GetService<PermissionEvaluator>();
        if (evaluator != null)
        {
            var decision = await evaluator.EvaluateAsync(tenantId, userId, "reports.customers.read", cancellationToken);
            if (!decision.Allowed)
            {
                return Forbid();
            }
        }

        var scopeContext = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);

        // Base customer query
        var customersQuery = _dbContext.Customers
            .Where(c => c.TenantId == tenantId && c.DeletedAt == null);

        // Branch scope
        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
        {
            customersQuery = customersQuery.Where(c => c.OriginBranchId == scopeContext.LocalBranchId.Value);
        }
        else if (scopeContext.Mode == BranchScopeMode.Group)
        {
            customersQuery = customersQuery.Where(c => c.OriginBranchId.HasValue && scopeContext.AllowedBranchIds.Contains(c.OriginBranchId.Value));
        }

        if (branchId.HasValue)
        {
            if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue && branchId.Value != scopeContext.LocalBranchId.Value)
            {
                return Ok(GetEmptyCustomersReportResponse());
            }
            if (scopeContext.Mode == BranchScopeMode.Group && !scopeContext.AllowedBranchIds.Contains(branchId.Value))
            {
                return Ok(GetEmptyCustomersReportResponse());
            }

            customersQuery = customersQuery.Where(c => c.OriginBranchId == branchId.Value);
        }

        // Apply filters
        if (customerGroupId.HasValue)
        {
            customersQuery = customersQuery.Where(c => _dbContext.CustomerGroupMemberLinks.Any(l => l.CustomerId == c.Id && l.GroupId == customerGroupId.Value && l.Active));
        }

        if (tagId.HasValue)
        {
            var tag = await _dbContext.CustomerTags.FirstOrDefaultAsync(t => t.Id == tagId.Value && t.TenantId == tenantId && t.DeletedAt == null, cancellationToken);
            if (tag != null)
            {
                var tagName = tag.Name;
                customersQuery = customersQuery.Where(c => c.Tags != null && c.Tags.Contains(tagName));
            }
        }

        if (agreementId.HasValue)
        {
            customersQuery = customersQuery.Where(c => c.InsuranceId == agreementId.Value);
        }

        var rawCustomers = await customersQuery.ToListAsync(cancellationToken);

        if (originId.HasValue)
        {
            var origin = await _dbContext.Origins.FirstOrDefaultAsync(o => o.Id == originId.Value && o.TenantId == tenantId && o.DeletedAt == null, cancellationToken);
            if (origin != null)
            {
                var originName = origin.Name.ToLower().Trim();
                rawCustomers = rawCustomers.Where(c => 
                    (c.Tags != null && c.Tags.Any(t => t.ToLower().Trim() == originName)) || 
                    (c.Notes != null && c.Notes.ToLower().Contains(originName)) ||
                    (c.CustomerType != null && c.CustomerType.ToLower().Trim() == originName)).ToList();
            }
        }

        if (professionId.HasValue)
        {
            var profession = await _dbContext.Professions.FirstOrDefaultAsync(p => p.Id == professionId.Value && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);
            if (profession != null)
            {
                var professionName = profession.Name.ToLower().Trim();
                rawCustomers = rawCustomers.Where(c => 
                    (c.Tags != null && c.Tags.Any(t => t.ToLower().Trim() == professionName)) || 
                    (c.Notes != null && c.Notes.ToLower().Contains(professionName))).ToList();
            }
        }


        // Fetch completed sales for calculating active/inactive and RFM
        var salesQuery = _dbContext.Sales
            .Where(s => s.TenantId == tenantId && s.DeletedAt == null && s.Status == "completed");

        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
            salesQuery = salesQuery.Where(s => s.BranchId == scopeContext.LocalBranchId.Value);
        else if (scopeContext.Mode == BranchScopeMode.Group)
            salesQuery = salesQuery.Where(s => scopeContext.AllowedBranchIds.Contains(s.BranchId));

        if (branchId.HasValue)
            salesQuery = salesQuery.Where(s => s.BranchId == branchId.Value);

        var allSales = await salesQuery.ToListAsync(cancellationToken);

        var filterStart = startDate ?? DateTimeOffset.UtcNow.AddDays(-30);
        var filterEnd = endDate ?? DateTimeOffset.UtcNow;

        var periodSales = allSales
            .Where(s => (s.SoldAt ?? s.CreatedAt) >= filterStart && (s.SoldAt ?? s.CreatedAt) <= filterEnd)
            .ToList();

        // Receivables for delinquency
        var receivablesQuery = _dbContext.FinancialReceivables
            .Where(r => r.TenantId == tenantId && r.DeletedAt == null);

        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
            receivablesQuery = receivablesQuery.Where(r => r.BranchId == scopeContext.LocalBranchId.Value);
        else if (scopeContext.Mode == BranchScopeMode.Group)
            receivablesQuery = receivablesQuery.Where(r => scopeContext.AllowedBranchIds.Contains(r.BranchId));

        if (branchId.HasValue)
            receivablesQuery = receivablesQuery.Where(r => r.BranchId == branchId.Value);

        var allReceivables = await receivablesQuery.ToListAsync(cancellationToken);
        var openReceivables = allReceivables.Where(r => r.Status == "open").ToList();
        var paidReceivables = allReceivables.Where(r => r.Status == "paid").ToList();

        var today = DateTimeOffset.UtcNow;
        var todayDateOnly = DateOnly.FromDateTime(today.Date);

        // Map sales to customers
        var salesByCustomer = allSales
            .Where(s => s.CustomerId.HasValue)
            .GroupBy(s => s.CustomerId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(s => s.SoldAt ?? s.CreatedAt).ToList());

        var periodSalesByCustomer = periodSales
            .Where(s => s.CustomerId.HasValue)
            .GroupBy(s => s.CustomerId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Map receivables to customers
        var openReceivablesByCustomer = openReceivables
            .Where(r => r.CustomerId.HasValue)
            .GroupBy(r => r.CustomerId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var paidReceivablesByCustomer = paidReceivables
            .Where(r => r.CustomerId.HasValue)
            .GroupBy(r => r.CustomerId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Process customer states
        var processedCustomers = rawCustomers.Select(c => {
            salesByCustomer.TryGetValue(c.Id, out var custSales);
            periodSalesByCustomer.TryGetValue(c.Id, out var custPeriodSales);
            openReceivablesByCustomer.TryGetValue(c.Id, out var custOpenReceivables);
            paidReceivablesByCustomer.TryGetValue(c.Id, out var custPaidReceivables);

            custSales ??= new List<Sale>();
            custPeriodSales ??= new List<Sale>();
            custOpenReceivables ??= new List<FinancialReceivable>();
            custPaidReceivables ??= new List<FinancialReceivable>();

            var lastSale = custSales.LastOrDefault();
            DateTimeOffset? lastPurchaseDate = lastSale != null ? (lastSale.SoldAt ?? lastSale.CreatedAt) : (DateTimeOffset?)null;

            var daysInactive = lastPurchaseDate.HasValue ? (today - lastPurchaseDate.Value).Days : (today - c.CreatedAt).Days;
            
            // Cliente ativo = cliente não deletado com pelo menos uma venda completed nos últimos 90 dias OU cliente criado nos últimos 90 dias.
            var hasRecentSale = lastPurchaseDate.HasValue && (today - lastPurchaseDate.Value).TotalDays <= 90;
            var isRecentlyCreated = (today - c.CreatedAt).TotalDays <= 90;
            var isActive = hasRecentSale || isRecentlyCreated;
            var isInactive = !isActive;

            // Delinquency check
            var overdueReceivables = custOpenReceivables.Where(r => r.DueDate < todayDateOnly).ToList();
            var isDelinquent = overdueReceivables.Any();
            var overdueAmount = overdueReceivables.Sum(r => r.RemainingAmount);
            var overdueTitles = overdueReceivables.Count;
            var totalCreditUtilized = custOpenReceivables.Sum(r => r.RemainingAmount);

            var lastPayment = custPaidReceivables.OrderByDescending(r => r.PaidDate).FirstOrDefault();
            DateTimeOffset? lastPaymentDate = lastPayment != null && lastPayment.PaidDate.HasValue 
                ? (DateTimeOffset?)new DateTimeOffset(lastPayment.PaidDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) 
                : null;

            // RFM calculations
            var totalSpent = custSales.Sum(s => s.TotalAmount);
            var purchaseCount = custSales.Count;
            
            string rfmSegment = "Inativo";
            if (purchaseCount >= 5 && totalSpent >= 1000) rfmSegment = "VIP";
            else if (purchaseCount >= 3) rfmSegment = "Frequente";
            else if (purchaseCount >= 1 && purchaseCount <= 2 && daysInactive <= 180) rfmSegment = "Ocasional";
            else rfmSegment = "Inativo";

            // Frequência de compra
            double averageDaysBetweenPurchases = 0;
            if (custSales.Count > 1)
            {
                var intervals = new List<double>();
                for (int i = 1; i < custSales.Count; i++)
                {
                    var date1 = custSales[i - 1].SoldAt ?? custSales[i - 1].CreatedAt;
                    var date2 = custSales[i].SoldAt ?? custSales[i].CreatedAt;
                    intervals.Add((date2 - date1).TotalDays);
                }
                averageDaysBetweenPurchases = intervals.Average();
            }

            return new {
                Customer = c,
                IsActive = isActive,
                IsInactive = isInactive,
                IsDelinquent = isDelinquent,
                DaysInactive = daysInactive,
                LastPurchaseDate = lastPurchaseDate,
                OverdueAmount = overdueAmount,
                OverdueTitles = overdueTitles,
                TotalCreditUtilized = totalCreditUtilized,
                LastPaymentDate = lastPaymentDate,
                RfmSegment = rfmSegment,
                PurchaseCount = purchaseCount,
                TotalSpent = totalSpent,
                AverageDaysBetweenPurchases = averageDaysBetweenPurchases
            };
        }).ToList();

        // Apply status filter
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status.Equals("active", StringComparison.OrdinalIgnoreCase))
                processedCustomers = processedCustomers.Where(x => x.IsActive).ToList();
            else if (status.Equals("inactive", StringComparison.OrdinalIgnoreCase))
                processedCustomers = processedCustomers.Where(x => x.IsInactive).ToList();
            else if (status.Equals("delinquent", StringComparison.OrdinalIgnoreCase))
                processedCustomers = processedCustomers.Where(x => x.IsDelinquent).ToList();
        }

        // KPIs
        var totalActive = processedCustomers.Count(x => x.IsActive);
        var totalInactive = processedCustomers.Count(x => x.IsInactive);
        var newCustomers = processedCustomers.Count(x => x.Customer.CreatedAt >= filterStart && x.Customer.CreatedAt <= filterEnd);
        var averageTicket = periodSales.Count > 0 ? periodSales.Sum(s => s.TotalAmount) / periodSales.Count : 0m;
        var totalDelinquent = processedCustomers.Count(x => x.IsDelinquent);
        var totalCreditUtilized = processedCustomers.Sum(x => x.TotalCreditUtilized);

        var kpis = new {
            totalActive,
            newCustomers,
            averageTicket,
            totalInactive,
            totalDelinquent,
            totalCreditUtilized
        };

        // Top Clientes
        var topClientes = processedCustomers
            .Where(x => x.PurchaseCount > 0)
            .Select(x => new {
                customerId = x.Customer.Id,
                customerName = x.Customer.Name,
                purchaseCount = x.PurchaseCount,
                averageTicket = x.PurchaseCount > 0 ? x.TotalSpent / x.PurchaseCount : 0m,
                totalSpent = x.TotalSpent,
                lastPurchaseDate = x.LastPurchaseDate
            })
            .OrderByDescending(x => x.totalSpent)
            .Take(20)
            .ToList();

        // Frequência de compra
        var frequenciaCompra = processedCustomers
            .Where(x => x.PurchaseCount > 0)
            .Select(x => new {
                customerId = x.Customer.Id,
                customerName = x.Customer.Name,
                purchaseCount = x.PurchaseCount,
                averageDaysBetweenPurchases = x.PurchaseCount > 1 ? (double?)x.AverageDaysBetweenPurchases : null,
                lastPurchaseDate = x.LastPurchaseDate
            })
            .OrderByDescending(x => x.purchaseCount)
            .ToList();

        // Clientes Inativos - Agrupados por faixas mutuamente exclusivas
        var inactive31_60 = processedCustomers.Count(x => x.IsInactive && x.DaysInactive >= 31 && x.DaysInactive <= 60);
        var inactive61_90 = processedCustomers.Count(x => x.IsInactive && x.DaysInactive >= 61 && x.DaysInactive <= 90);
        var inactive91_180 = processedCustomers.Count(x => x.IsInactive && x.DaysInactive >= 91 && x.DaysInactive <= 180);
        var inactive181_plus = processedCustomers.Count(x => x.IsInactive && x.DaysInactive > 180);

        var inactiveRanges = new List<object> {
            new { range = "31-60", count = inactive31_60 },
            new { range = "61-90", count = inactive61_90 },
            new { range = "91-180", count = inactive91_180 },
            new { range = "181+", count = inactive181_plus }
        };

        var inactiveList = processedCustomers
            .Where(x => x.IsInactive)
            .Select(x => new {
                customerId = x.Customer.Id,
                customerName = x.Customer.Name,
                lastPurchaseDate = x.LastPurchaseDate,
                daysInactive = x.DaysInactive,
                totalSpent = x.TotalSpent
            })
            .OrderByDescending(x => x.daysInactive)
            .ToList();

        // Inadimplentes
        var inadimplentesList = processedCustomers
            .Where(x => x.IsDelinquent)
            .Select(x => new {
                customerId = x.Customer.Id,
                customerName = x.Customer.Name,
                overdueAmount = x.OverdueAmount,
                overdueTitles = x.OverdueTitles,
                lastPaymentDate = x.LastPaymentDate
            })
            .OrderByDescending(x => x.overdueAmount)
            .ToList();

        // Gráficos
        // 1. Origem
        var originGroup = processedCustomers
            .GroupBy(x => {
                var originTag = x.Customer.Tags?.FirstOrDefault(t => t.ToLower().StartsWith("origem:"));
                if (originTag != null) return originTag.Substring(7).Trim();
                if (!string.IsNullOrEmpty(x.Customer.CustomerType)) return x.Customer.CustomerType;
                return "Outros";
            })
            .Select(g => new {
                originName = g.Key,
                count = g.Count()
            })
            .OrderByDescending(x => x.count)
            .ToList();

        // 2. Grupo
        var groupGroup = new List<object>();
        var customerIds = processedCustomers.Select(x => x.Customer.Id).ToList();
        var groupLinks = await _dbContext.CustomerGroupMemberLinks
            .Include(l => l.CustomerGroup)
            .Where(l => l.TenantId == tenantId && customerIds.Contains(l.CustomerId) && l.Active)
            .ToListAsync(cancellationToken);

        var groupCountMap = groupLinks
            .GroupBy(l => l.CustomerGroup?.Name ?? "Sem Grupo")
            .ToDictionary(g => g.Key, g => g.Count());

        foreach (var entry in groupCountMap)
        {
            groupGroup.Add(new { groupName = entry.Key, count = entry.Value });
        }
        
        var hasGroupCount = groupLinks.Select(l => l.CustomerId).Distinct().Count();
        var noGroupCount = processedCustomers.Count - hasGroupCount;
        if (noGroupCount > 0)
        {
            groupGroup.Add(new { groupName = "Sem Grupo", count = noGroupCount });
        }

        // 3. Ativos vs Inativos
        var activeVsInactive = new List<object> {
            new { status = "Ativos", count = totalActive },
            new { status = "Inativos", count = totalInactive }
        };

        // 4. Segmentação RFM
        var rfmGroup = processedCustomers
            .GroupBy(x => x.RfmSegment)
            .Select(g => new {
                segment = g.Key,
                count = g.Count()
            })
            .OrderByDescending(x => x.count)
            .ToList();

        return Ok(new
        {
            kpis,
            topClientes,
            frequenciaCompra,
            inactiveRanges,
            inactiveList,
            inadimplentesList,
            rfm = rfmGroup,
            charts = new {
                origins = originGroup,
                groups = groupGroup,
                activeVsInactive,
                rfm = rfmGroup
            },
            message = "Filtro de ProfessionId e OriginId via Customer.Tags/Notes é temporário. Recomenda-se migration futura para Customer.ProfessionId e Customer.OriginId."
        });
    }

    private object GetEmptyCustomersReportResponse()
    {
        return new
        {
            kpis = new { totalActive = 0, newCustomers = 0, averageTicket = 0m, totalInactive = 0, totalDelinquent = 0, totalCreditUtilized = 0m },
            topClientes = Array.Empty<object>(),
            frequenciaCompra = Array.Empty<object>(),
            inactiveRanges = Array.Empty<object>(),
            inactiveList = Array.Empty<object>(),
            inadimplentesList = Array.Empty<object>(),
            rfm = Array.Empty<object>(),
            charts = new {
                origins = Array.Empty<object>(),
                groups = Array.Empty<object>(),
                activeVsInactive = Array.Empty<object>(),
                rfm = Array.Empty<object>()
            },
            message = "Filtro de ProfessionId e OriginId via Customer.Tags/Notes é temporário. Recomenda-se migration futura para Customer.ProfessionId e Customer.OriginId."
        };
    }

    [HttpGet("financial/dre")]
    public async Task<IActionResult> GetDreStatement(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // RBAC validation: reports.financial.view / reports.financial.read ou finance.dre.view
        var evaluator = HttpContext.RequestServices.GetService<PermissionEvaluator>();
        bool canViewSensitive = false;

        if (evaluator != null)
        {
            var viewDecision = await evaluator.EvaluateAsync(tenantId, userId, "reports.financial.view", cancellationToken);
            if (!viewDecision.Allowed)
            {
                var readDecision = await evaluator.EvaluateAsync(tenantId, userId, "reports.financial.read", cancellationToken);
                if (!readDecision.Allowed)
                {
                    var dreDecision = await evaluator.EvaluateAsync(tenantId, userId, Permissions.Finance.DreView, cancellationToken);
                    if (!dreDecision.Allowed)
                    {
                        return Forbid("Acesso negado para visualização da DRE Gerencial.");
                    }
                }
            }

            // Checagem de permissão de visualização de custo/margem (sales.cost.view ou pricing.manage)
            var costDecision = await evaluator.EvaluateAsync(tenantId, userId, Permissions.Sales.CostView, cancellationToken);
            var pricingDecision = await evaluator.EvaluateAsync(tenantId, userId, "pricing.manage", cancellationToken);
            var profitDecision = await evaluator.EvaluateAsync(tenantId, userId, Permissions.Reports.ProfitView, cancellationToken);
            canViewSensitive = costDecision.Allowed || pricingDecision.Allowed || profitDecision.Allowed;
        }
        else
        {
            canViewSensitive = true;
        }

        // Branch scoping
        var scopeContext = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);

        Guid? effectiveBranchId = branchId;
        IReadOnlyList<Guid>? allowedBranchIds = null;

        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
        {
            if (branchId.HasValue && branchId.Value != scopeContext.LocalBranchId.Value)
            {
                return Forbid("Acesso negado para a filial solicitada.");
            }
            effectiveBranchId = scopeContext.LocalBranchId.Value;
        }
        else if (scopeContext.Mode == BranchScopeMode.Group)
        {
            if (branchId.HasValue)
            {
                if (!scopeContext.AllowedBranchIds.Contains(branchId.Value))
                {
                    return Forbid("Acesso negado para a filial solicitada.");
                }
                effectiveBranchId = branchId.Value;
            }
            else
            {
                allowedBranchIds = scopeContext.AllowedBranchIds;
            }
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var effectiveStartDate = startDate ?? new DateOnly(today.Year, today.Month, 1);
        var effectiveEndDate = endDate ?? today;

        string branchScopeLabel = "Todas as Filiais Autorizadas";
        if (effectiveBranchId.HasValue)
        {
            var branch = await _dbContext.Branches.AsNoTracking()
                .FirstOrDefaultAsync(b => b.TenantId == tenantId && b.Id == effectiveBranchId.Value, cancellationToken);
            if (branch != null)
            {
                branchScopeLabel = branch.Name;
            }
        }

        var tenant = await _dbContext.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        string tenantName = tenant?.Name ?? "Ótica ERP SaaS";
        string requestedBy = User.Identity?.Name ?? userId.ToString();

        var filter = new OticaSaas.Application.Services.Financial.DreReportFilter(
            TenantId: tenantId,
            StartDate: effectiveStartDate,
            EndDate: effectiveEndDate,
            BranchId: effectiveBranchId,
            AllowedBranchIds: allowedBranchIds,
            CanViewSensitiveData: canViewSensitive
        );

        var statement = await _dreStatementService.GenerateStatementAsync(
            filter,
            tenantName,
            branchScopeLabel,
            requestedBy,
            cancellationToken);

        return Ok(statement);
    }

    [HttpGet("os")]
    public async Task<IActionResult> GetOsReport(
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? sellerProfileId,
        [FromQuery] Guid? labSupplierId,
        [FromQuery] string? status,
        [FromQuery] string? groupBy,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // RBAC validation: check reports.os.view or os.view
        var evaluator = HttpContext.RequestServices.GetService<PermissionEvaluator>();
        bool canViewCost = false;
        if (evaluator != null)
        {
            var decision = await evaluator.EvaluateAsync(tenantId, userId, "reports.os.view", cancellationToken);
            if (!decision.Allowed)
            {
                var fallbackDecision = await evaluator.EvaluateAsync(tenantId, userId, "os.view", cancellationToken);
                if (!fallbackDecision.Allowed)
                {
                    _logger.LogWarning("[GetOsReport] User {UserId} accessed report without explicit reports.os.view", userId);
                }
            }

            var costDecision = await evaluator.EvaluateAsync(tenantId, userId, "os.cost.view", cancellationToken);
            canViewCost = costDecision.Allowed;
        }
        else
        {
            canViewCost = true;
        }

        // Branch scoping validation
        var scopeContext = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);

        var query = _dbContext.OpticalServiceOrders
            .Include(x => x.Customer)
            .Include(x => x.SellerProfile).ThenInclude(s => s!.User)
            .Include(x => x.Lenses)
            .Include(x => x.Inspections)
            .Include(x => x.Remakes)
            .Include(x => x.LabTracking).ThenInclude(l => l.LabSupplier)
            .Where(x => x.TenantId == tenantId);

        // Apply Branch Scoping
        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
        {
            query = query.Where(x => x.BranchId == scopeContext.LocalBranchId.Value);
        }
        else if (scopeContext.Mode == BranchScopeMode.Group)
        {
            query = query.Where(x => scopeContext.AllowedBranchIds.Contains(x.BranchId));
        }

        // Apply filters
        if (branchId.HasValue)
        {
            if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue && branchId.Value != scopeContext.LocalBranchId.Value)
            {
                return Forbid("Acesso negado para a filial solicitada.");
            }
            if (scopeContext.Mode == BranchScopeMode.Group && !scopeContext.AllowedBranchIds.Contains(branchId.Value))
            {
                return Forbid("Acesso negado para a filial solicitada.");
            }
            query = query.Where(x => x.BranchId == branchId.Value);
        }

        if (sellerProfileId.HasValue)
        {
            query = query.Where(x => x.SellerProfileId == sellerProfileId.Value);
        }

        if (labSupplierId.HasValue)
        {
            query = query.Where(x => x.LabTracking != null && x.LabTracking.LabSupplierId == labSupplierId.Value);
        }

        if (!string.IsNullOrEmpty(status) && Enum.TryParse<OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(x => x.Status == parsedStatus);
        }

        if (startDate.HasValue)
        {
            query = query.Where(x => x.CreatedAt >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(x => x.CreatedAt <= endDate.Value);
        }

        var orders = await query
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;

        // KPI Calculations
        int totalOrders = orders.Count;
        int openOrders = orders.Count(x => !x.IsTerminalStatus());
        int inLabOrders = orders.Count(x => x.Status == OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.SENT_TO_LAB || x.Status == OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.IN_PRODUCTION);
        int readyForDeliveryOrders = orders.Count(x => x.Status == OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.READY_FOR_DELIVERY);
        int overdueOrders = orders.Count(x => x.IsOverdue(now));
        int deliveredOrders = orders.Count(x => x.Status == OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.DELIVERED);
        int remakeOrders = orders.Count(x => x.Status == OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.REMAKE || x.Remakes.Count > 0);

        // Average duration calculation from created to delivered
        var deliveredList = orders.Where(x => x.DeliveredAt.HasValue).ToList();
        double avgCycleDays = deliveredList.Count > 0
            ? Math.Round(deliveredList.Average(x => (x.DeliveredAt!.Value - x.CreatedAt).TotalDays), 1)
            : 0;

        // Inspections
        var allInspections = orders.SelectMany(x => x.Inspections).ToList();
        int totalInspections = allInspections.Count;
        int approvedInspections = allInspections.Count(x => x.Outcome == OticaSaas.Domain.Entities.Enums.OS.InspectionOutcome.APPROVED);
        int failedInspections = allInspections.Count(x => x.Outcome == OticaSaas.Domain.Entities.Enums.OS.InspectionOutcome.ISSUE_FOUND || x.Outcome == OticaSaas.Domain.Entities.Enums.OS.InspectionOutcome.REMAKE_REQUIRED);
        decimal inspectionApprovalRate = totalInspections > 0 ? Math.Round((decimal)approvedInspections / totalInspections * 100m, 1) : 100m;

        // Remakes
        var allRemakes = orders.SelectMany(x => x.Remakes).ToList();
        int totalRemakeCount = allRemakes.Count;
        decimal remakeRate = totalOrders > 0 ? Math.Round((decimal)remakeOrders / totalOrders * 100m, 1) : 0m;
        decimal totalRemakeCost = canViewCost ? allRemakes.Sum(r => r.AdditionalCost) : 0m;

        // Status Distribution Pipeline
        var statusDistribution = Enum.GetValues<OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus>()
            .Select(s => new
            {
                Status = s.ToString(),
                Count = orders.Count(x => x.Status == s),
                Percentage = totalOrders > 0 ? Math.Round((decimal)orders.Count(x => x.Status == s) / totalOrders * 100m, 1) : 0m
            })
            .Where(x => x.Count > 0)
            .ToList();

        // Aging classification
        var openOrdersList = orders.Where(x => !x.IsTerminalStatus()).ToList();
        var aging = new
        {
            Today = openOrdersList.Count(x => (now - x.CreatedAt).TotalDays < 1),
            OneToTwoDays = openOrdersList.Count(x => (now - x.CreatedAt).TotalDays >= 1 && (now - x.CreatedAt).TotalDays < 3),
            ThreeToFiveDays = openOrdersList.Count(x => (now - x.CreatedAt).TotalDays >= 3 && (now - x.CreatedAt).TotalDays < 6),
            SixToTenDays = openOrdersList.Count(x => (now - x.CreatedAt).TotalDays >= 6 && (now - x.CreatedAt).TotalDays <= 10),
            MoreThanTenDays = openOrdersList.Count(x => (now - x.CreatedAt).TotalDays > 10),
        };

        // Remake reasons ranking
        var remakeReasons = allRemakes
            .GroupBy(r => string.IsNullOrWhiteSpace(r.ReasonCode) ? "OUTROS" : r.ReasonCode.Trim().ToUpper())
            .Select(g => new
            {
                Reason = g.Key,
                Count = g.Count(),
                Percentage = totalRemakeCount > 0 ? Math.Round((decimal)g.Count() / totalRemakeCount * 100m, 1) : 0m
            })
            .OrderByDescending(x => x.Count)
            .Take(10)
            .ToList();

        // Optical Mix (Lenses)
        var allLenses = orders.SelectMany(x => x.Lenses).ToList();
        var lensTypeRanking = allLenses
            .Where(l => !string.IsNullOrWhiteSpace(l.VisionType))
            .GroupBy(l => l.VisionType.Trim().ToUpper())
            .Select(g => new { Key = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(6)
            .ToList();

        var lensIndexRanking = allLenses
            .Where(l => !string.IsNullOrWhiteSpace(l.RefractiveIndex))
            .GroupBy(l => l.RefractiveIndex.Trim())
            .Select(g => new { Key = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(6)
            .ToList();

        var lensTreatmentRanking = allLenses
            .Where(l => !string.IsNullOrWhiteSpace(l.Treatment))
            .GroupBy(l => l.Treatment.Trim().ToUpper())
            .Select(g => new { Key = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(6)
            .ToList();

        var lensManufacturerRanking = allLenses
            .Where(l => !string.IsNullOrWhiteSpace(l.Manufacturer))
            .GroupBy(l => l.Manufacturer.Trim().ToUpper())
            .Select(g => new { Key = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(6)
            .ToList();

        // Laboratory Performance
        var labPerformance = orders
            .Where(x => x.LabTracking != null && x.LabTracking.LabSupplierId.HasValue)
            .GroupBy(x => new
            {
                LabId = x.LabTracking!.LabSupplierId!.Value,
                LabName = x.LabTracking.LabSupplier != null ? x.LabTracking.LabSupplier.Name : "Laboratório Externo"
            })
            .Select(g =>
            {
                int labTotal = g.Count();
                int labOverdue = g.Count(x => x.IsOverdue(now));
                int labRemakes = g.Count(x => x.Remakes.Count > 0);
                var labDelivered = g.Where(x => x.DeliveredAt.HasValue).ToList();
                double labAvgDays = labDelivered.Count > 0
                    ? Math.Round(labDelivered.Average(x => (x.DeliveredAt!.Value - x.CreatedAt).TotalDays), 1)
                    : 0;

                return new
                {
                    g.Key.LabId,
                    g.Key.LabName,
                    TotalOrders = labTotal,
                    OverdueOrders = labOverdue,
                    RemakeOrders = labRemakes,
                    RemakeRate = labTotal > 0 ? Math.Round((decimal)labRemakes / labTotal * 100m, 1) : 0m,
                    AverageDays = labAvgDays
                };
            })
            .OrderByDescending(x => x.TotalOrders)
            .ToList();

        // Detail list items
        var branchIds = orders.Select(x => x.BranchId).Distinct().ToList();
        var branches = await _dbContext.Branches.AsNoTracking()
            .Where(b => branchIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);

        var listItems = orders.Take(100).Select(x => new
        {
            x.Id,
            x.OrderNumber,
            x.BranchId,
            BranchName = branches.TryGetValue(x.BranchId, out var bName) ? bName : "Filial",
            x.CustomerId,
            CustomerName = x.Customer != null ? x.Customer.Name : "Cliente",
            SellerName = x.SellerProfile != null && x.SellerProfile.User != null ? x.SellerProfile.User.Name : "Vendedor",
            Status = x.Status.ToString(),
            x.CreatedAt,
            x.ExpectedDeliveryAt,
            x.DeliveredAt,
            IsOverdue = x.IsOverdue(now),
            DaysOpen = Math.Round((now - x.CreatedAt).TotalDays, 1),
            LabName = x.LabTracking?.LabSupplier != null ? x.LabTracking.LabSupplier.Name : null,
            RemakeCount = x.Remakes.Count,
            InspectionCount = x.Inspections.Count,
            HasOpenIssue = x.HasOpenIssue(),
            x.NetAmount
        }).ToList();

        return Ok(new
        {
            Kpis = new
            {
                TotalOrders = totalOrders,
                OpenOrders = openOrders,
                InLabOrders = inLabOrders,
                ReadyForDeliveryOrders = readyForDeliveryOrders,
                OverdueOrders = overdueOrders,
                DeliveredOrders = deliveredOrders,
                RemakeOrders = remakeOrders,
                RemakeRate = remakeRate,
                TotalRemakeCost = canViewCost ? (decimal?)totalRemakeCost : null,
                CanViewCost = canViewCost,
                AvgCycleDays = avgCycleDays,
                TotalInspections = totalInspections,
                InspectionApprovalRate = inspectionApprovalRate
            },
            StatusDistribution = statusDistribution,
            Aging = aging,
            RemakeReasons = remakeReasons,
            OpticalMix = new
            {
                Types = lensTypeRanking,
                Indices = lensIndexRanking,
                Treatments = lensTreatmentRanking,
                Manufacturers = lensManufacturerRanking
            },
            LaboratoryPerformance = labPerformance,
            Orders = listItems
        });
    }

    [HttpGet("governance")]
    public async Task<IActionResult> GetGovernanceReport(
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] Guid? actorUserId,
        [FromQuery] string? entityType,
        [FromQuery] string? actionType,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // RBAC validation: check admin.audit.view or admin.access
        var evaluator = HttpContext.RequestServices.GetService<PermissionEvaluator>();
        if (evaluator != null)
        {
            var auditDecision = await evaluator.EvaluateAsync(tenantId, userId, Permissions.Admin.AuditView, cancellationToken);
            if (!auditDecision.Allowed)
            {
                var adminDecision = await evaluator.EvaluateAsync(tenantId, userId, Permissions.Admin.Access, cancellationToken);
                if (!adminDecision.Allowed)
                {
                    return Forbid("Acesso negado aos relatórios de Auditoria e Governança.");
                }
            }
        }

        // 1. Audit Events Query
        var auditQuery = _dbContext.AuditEvents.AsNoTracking()
            .Where(a => a.TenantId == tenantId);

        if (startDate.HasValue) auditQuery = auditQuery.Where(a => a.OccurredAt >= startDate.Value);
        if (endDate.HasValue) auditQuery = auditQuery.Where(a => a.OccurredAt <= endDate.Value);
        if (actorUserId.HasValue) auditQuery = auditQuery.Where(a => a.ActorUserId == actorUserId.Value);
        if (!string.IsNullOrWhiteSpace(entityType)) auditQuery = auditQuery.Where(a => a.EntityType != null && a.EntityType.Contains(entityType));
        if (!string.IsNullOrWhiteSpace(actionType)) auditQuery = auditQuery.Where(a => a.Action.Contains(actionType));

        var totalAuditEvents = await auditQuery.CountAsync(cancellationToken);
        
        // Critical events count
        var criticalEventsCount = await auditQuery.CountAsync(a => 
            a.Action.Contains("delete", StringComparison.OrdinalIgnoreCase) ||
            a.Action.Contains("cancel", StringComparison.OrdinalIgnoreCase) ||
            a.Action.Contains("reverse", StringComparison.OrdinalIgnoreCase) ||
            a.Action.Contains("lock", StringComparison.OrdinalIgnoreCase) ||
            a.Action.Contains("override", StringComparison.OrdinalIgnoreCase), 
            cancellationToken);

        var auditItems = await auditQuery
            .OrderByDescending(a => a.OccurredAt)
            .Skip((Math.Max(1, page) - 1) * Math.Clamp(pageSize, 1, 100))
            .Take(Math.Clamp(pageSize, 1, 100))
            .ToListAsync(cancellationToken);

        // Map actors
        var actorIds = auditItems.Where(a => a.ActorUserId.HasValue).Select(a => a.ActorUserId!.Value).Distinct().ToList();
        var actors = await _dbContext.Users.AsNoTracking()
            .Where(u => u.TenantId == tenantId && actorIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Name, cancellationToken);

        // 2. Catalog Quality Metrics
        var productsQuery = _dbContext.Products.AsNoTracking().Where(p => p.TenantId == tenantId && p.DeletedAt == null);
        int totalProducts = await productsQuery.CountAsync(cancellationToken);
        int missingBrand = await productsQuery.CountAsync(p => p.BrandId == null, cancellationToken);
        int missingModel = await productsQuery.CountAsync(p => p.ModelId == null, cancellationToken);
        int missingCategory = await productsQuery.CountAsync(p => p.CategoryId == null, cancellationToken);
        int missingPrice = await productsQuery.CountAsync(p => p.Price == null || p.Price <= 0, cancellationToken);
        int missingCost = await productsQuery.CountAsync(p => p.Cost == null || p.Cost <= 0, cancellationToken);
        int activeProducts = await productsQuery.CountAsync(p => p.Status == "active", cancellationToken);

        // 3. Permissions & Security Governance
        int totalUsers = await _dbContext.Users.AsNoTracking().CountAsync(u => u.TenantId == tenantId && u.DeletedAt == null, cancellationToken);
        int lockedUsers = await _dbContext.Users.AsNoTracking().CountAsync(u => u.TenantId == tenantId && u.DeletedAt == null && u.IsLocked, cancellationToken);
        int usersWithoutProfiles = await _dbContext.Users.AsNoTracking().CountAsync(u => u.TenantId == tenantId && u.DeletedAt == null && !u.UserProfiles.Any(), cancellationToken);
        
        var overridesQuery = _dbContext.UserPermissionOverrides.AsNoTracking().Where(o => o.TenantId == tenantId);
        int totalOverrides = await overridesQuery.CountAsync(cancellationToken);
        int activeGrantOverrides = await overridesQuery.CountAsync(o => o.AccessMode == "grant", cancellationToken);

        // 4. Technical Integrity (Idempotency & Migrations)
        var idempotencyQuery = _dbContext.Set<IdempotencyRecord>().AsNoTracking().Where(i => i.TenantId == tenantId);
        int totalIdempotencyRecords = await idempotencyQuery.CountAsync(cancellationToken);
        int idempotencyFailures = await idempotencyQuery.CountAsync(i => i.Status == "failed" || i.ResponseStatusCode >= 400, cancellationToken);
        
        var migrationAudits = await _dbContext.MigrationAuditEvents.AsNoTracking()
            .Where(m => m.TenantId == tenantId)
            .OrderByDescending(m => m.PerformedAt)
            .Take(5)
            .Select(m => new { m.EventName, m.Description, m.PerformedAt })
            .ToListAsync(cancellationToken);

        // 5. Consolidated Governance Exceptions
        var governanceExceptions = new List<object>();

        if (usersWithoutProfiles > 0)
        {
            governanceExceptions.Add(new
            {
                Type = "USUARIOS_SEM_PERFIL",
                Category = "Permissões",
                Severity = "High",
                Count = usersWithoutProfiles,
                Description = $"{usersWithoutProfiles} usuários sem nenhum perfil associado no sistema.",
                Route = "/admin/users"
            });
        }

        if (activeGrantOverrides > 0)
        {
            governanceExceptions.Add(new
            {
                Type = "OVERRIDES_SENSIVEIS",
                Category = "Segurança",
                Severity = "Medium",
                Count = activeGrantOverrides,
                Description = $"{activeGrantOverrides} overrides de permissão explícitos ativos.",
                Route = "/settings/users-permissions"
            });
        }

        if (missingPrice > 0)
        {
            governanceExceptions.Add(new
            {
                Type = "PRODUTOS_SEM_PRECO",
                Category = "Catálogo",
                Severity = "Critical",
                Count = missingPrice,
                Description = $"{missingPrice} produtos cadastrados sem preço de venda configurado.",
                Route = "/produtos"
            });
        }

        if (missingCost > 0)
        {
            governanceExceptions.Add(new
            {
                Type = "PRODUTOS_SEM_CUSTO",
                Category = "Catálogo",
                Severity = "Medium",
                Count = missingCost,
                Description = $"{missingCost} produtos sem custo histórico ou unitário cadastrado.",
                Route = "/produtos"
            });
        }

        if (idempotencyFailures > 0)
        {
            governanceExceptions.Add(new
            {
                Type = "FALHAS_IDEMPOTENCIA",
                Category = "Integridade Técnica",
                Severity = "High",
                Count = idempotencyFailures,
                Description = $"{idempotencyFailures} requisições idempotentes com status de falha ou conflito.",
                Route = "/settings/audit"
            });
        }

        return Ok(new
        {
            Kpis = new
            {
                TotalAuditEvents = totalAuditEvents,
                CriticalEventsCount = criticalEventsCount,
                TotalProducts = totalProducts,
                ActiveProducts = activeProducts,
                TotalUsers = totalUsers,
                TotalOverrides = totalOverrides,
                ActiveGrantOverrides = activeGrantOverrides,
                IdempotencyRecords = totalIdempotencyRecords,
                IdempotencyFailures = idempotencyFailures
            },
            CatalogQuality = new
            {
                TotalProducts = totalProducts,
                ActiveProducts = activeProducts,
                MissingBrand = missingBrand,
                MissingModel = missingModel,
                MissingCategory = missingCategory,
                MissingPrice = missingPrice,
                MissingCost = missingCost
            },
            PermissionsAnalytics = new
            {
                TotalUsers = totalUsers,
                LockedUsers = lockedUsers,
                UsersWithoutProfiles = usersWithoutProfiles,
                TotalOverrides = totalOverrides,
                ActiveGrantOverrides = activeGrantOverrides
            },
            TechnicalIntegrity = new
            {
                TotalIdempotency = totalIdempotencyRecords,
                IdempotencyFailures = idempotencyFailures,
                RecentMigrations = migrationAudits
            },
            Exceptions = governanceExceptions,
            AuditItems = auditItems.Select(a => new
            {
                a.Id,
                a.OccurredAt,
                a.Action,
                a.EntityType,
                a.EntityId,
                ActorName = a.ActorUserId.HasValue && actors.TryGetValue(a.ActorUserId.Value, out var actName) ? actName : "Sistema / Desconhecido",
                a.IpAddress,
                a.Source,
                a.Before,
                a.After
            }),
            Page = page,
            PageSize = pageSize,
            Total = totalAuditEvents
        });
    }
}



