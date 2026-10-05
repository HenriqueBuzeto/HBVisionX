using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Security;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/commercial-reports")]
public class CommercialReportsController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly BranchScopeResolver _branchScopeResolver;
    private readonly ILogger<CommercialReportsController> _logger;

    public CommercialReportsController(AppDbContext dbContext, BranchScopeResolver branchScopeResolver, ILogger<CommercialReportsController> logger)
    {
        _dbContext = dbContext;
        _branchScopeResolver = branchScopeResolver;
        _logger = logger;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] Guid? branchId,
        CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        
        var start = startDate ?? DateTimeOffset.UtcNow.AddDays(-30);
        var end = endDate ?? DateTimeOffset.UtcNow;
        
        // Allowed Branches
        var scope = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, ct);
        
        // Sales Base Query
        var salesQuery = _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= start && s.SoldAt <= end);
            
        if (scope.Mode == BranchScopeMode.Local && scope.LocalBranchId.HasValue)
            salesQuery = salesQuery.Where(s => s.BranchId == scope.LocalBranchId.Value);
        else if (scope.Mode == BranchScopeMode.Group)
            salesQuery = salesQuery.Where(s => scope.AllowedBranchIds.Contains(s.BranchId));
            
        if (branchId.HasValue)
            salesQuery = salesQuery.Where(s => s.BranchId == branchId.Value);
            
        var sales = await salesQuery.Select(s => new {
            s.Id, s.SubtotalAmount, s.DiscountAmount, s.TotalAmount, s.CustomerId
        }).ToListAsync(ct);

        var saleIds = sales.Select(s => s.Id).ToList();

        // Items Sold
        var itemsCount = await _dbContext.SaleItems
            .AsNoTracking()
            .Where(si => saleIds.Contains(si.SaleId))
            .SumAsync(si => si.Quantity, ct);
            
        // Returns
        var returnsQuery = _dbContext.Returns
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.Status == OticaSaas.Domain.Constants.ReturnStatus.Completed && r.CreatedAt >= start && r.CreatedAt <= end);
            
        if (branchId.HasValue) returnsQuery = returnsQuery.Where(r => r.BranchId == branchId.Value);
        
        var returnedAmount = await returnsQuery.SumAsync(r => r.TotalRefundAmount, ct);
        var returnCount = await returnsQuery.CountAsync(ct);

        // Commissions
        var commsQuery = _dbContext.CommissionEntries
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.Status != "CANCELLED" && c.CreatedAt >= start && c.CreatedAt <= end);
        if (branchId.HasValue) commsQuery = commsQuery.Where(c => c.BranchId == branchId.Value);
        var commissionTotal = await commsQuery.SumAsync(c => c.NetAmount, ct);
        
        // Goals
        var goalsQuery = _dbContext.SalesGoals
            .AsNoTracking()
            .Where(g => g.TenantId == tenantId && g.PeriodStart <= end && g.PeriodEnd >= start);
        if (branchId.HasValue) goalsQuery = goalsQuery.Where(g => g.BranchId == branchId.Value);
        
        var goals = await goalsQuery.ToListAsync(ct);
        var totalGoal = goals.Sum(g => g.TargetAmount);
        var totalAchieved = goals.Sum(g => g.AchievedAmount);
        var goalProgress = totalGoal > 0 ? (totalAchieved / totalGoal) * 100 : 0;

        // KPI Calculations
        var faturamentoBruto = sales.Sum(s => s.SubtotalAmount);
        var faturamentoLiquido = sales.Sum(s => s.TotalAmount);
        var quantidadeVendas = sales.Count;
        var ticketMedio = quantidadeVendas > 0 ? faturamentoLiquido / quantidadeVendas : 0;
        var clientesUnicos = sales.Select(s => s.CustomerId).Distinct().Count();
        var descontos = sales.Sum(s => s.DiscountAmount);
        var liquidoAposDevolucao = faturamentoLiquido - returnedAmount;

        return Ok(new {
            grossSales = faturamentoBruto,
            netSales = faturamentoLiquido,
            salesCount = quantidadeVendas,
            averageTicket = ticketMedio,
            itemsSold = itemsCount,
            customersServed = clientesUnicos,
            discounts = descontos,
            returnedAmount = returnedAmount,
            returnsCount = returnCount,
            netAfterReturns = liquidoAposDevolucao,
            commissionGenerated = commissionTotal,
            goalProgress = goalProgress
        });
    }

    [HttpGet("sellers")]
    public async Task<IActionResult> GetSellers(
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] Guid? branchId,
        CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var start = startDate ?? DateTimeOffset.UtcNow.AddDays(-30);
        var end = endDate ?? DateTimeOffset.UtcNow;
        
        var salesQuery = _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.SellerUser)
            .Where(s => s.TenantId == tenantId && s.Status == "completed" && s.SoldAt >= start && s.SoldAt <= end && s.SellerUserId != null);
            
        if (branchId.HasValue) salesQuery = salesQuery.Where(s => s.BranchId == branchId.Value);

        var sales = await salesQuery.ToListAsync(ct);
        
        var commsQuery = _dbContext.CommissionEntries
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.Status != "CANCELLED" && c.CreatedAt >= start && c.CreatedAt <= end);
        if (branchId.HasValue) commsQuery = commsQuery.Where(c => c.BranchId == branchId.Value);
        var commissions = await commsQuery.ToListAsync(ct);
        
        var sellerStats = sales.GroupBy(s => s.SellerUserId)
            .Select(g => {
                var sellerName = g.First().SellerUser?.Name ?? "Vendedor " + g.Key;
                var netSales = g.Sum(x => x.TotalAmount);
                var qty = g.Count();
                var comms = commissions.Where(c => c.SellerId == g.Key).Sum(c => c.NetAmount);
                return new {
                    sellerId = g.Key,
                    name = sellerName,
                    salesCount = qty,
                    netSales = netSales,
                    averageTicket = qty > 0 ? netSales / qty : 0,
                    commission = comms
                };
            }).OrderByDescending(x => x.netSales).ToList();

        return Ok(new { sellers = sellerStats });
    }

    [HttpGet("products")]
    public async Task<IActionResult> GetProducts(
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] Guid? branchId,
        CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var start = startDate ?? DateTimeOffset.UtcNow.AddDays(-30);
        var end = endDate ?? DateTimeOffset.UtcNow;
        
        var saleItemsQuery = _dbContext.SaleItems
            .AsNoTracking()
            .Include(si => si.Product)
            .Include(si => si.Sale)
            .Where(si => si.TenantId == tenantId && si.Sale.Status == "completed" && si.Sale.SoldAt >= start && si.Sale.SoldAt <= end && si.ProductId != null);
            
        if (branchId.HasValue) saleItemsQuery = saleItemsQuery.Where(si => si.Sale.BranchId == branchId.Value);

        var items = await saleItemsQuery.ToListAsync(ct);
        
        var productStats = items.GroupBy(i => i.ProductId)
            .Select(g => {
                var first = g.First();
                var pName = first.Product?.Name ?? first.Description;
                var qty = g.Sum(x => x.Quantity);
                var revenue = g.Sum(x => x.LineTotal);
                return new {
                    productId = g.Key,
                    name = pName,
                    quantitySold = qty,
                    netRevenue = revenue,
                    averagePrice = qty > 0 ? revenue / qty : 0
                };
            }).OrderByDescending(x => x.quantitySold).ToList();

        return Ok(new { products = productStats });
    }

    [HttpGet("gift-cards")]
    public async Task<IActionResult> GetGiftCards(
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] Guid? branchId,
        CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var start = startDate ?? DateTimeOffset.UtcNow.AddDays(-30);
        var end = endDate ?? DateTimeOffset.UtcNow;
        
        var txQuery = _dbContext.GiftCardTransactions
            .AsNoTracking()
            .Where(t => t.TenantId == tenantId && t.CreatedAt >= start && t.CreatedAt <= end);
            
        if (branchId.HasValue) txQuery = txQuery.Where(t => t.BranchId == branchId.Value);
        
        var transactions = await txQuery.ToListAsync(ct);
        
        var issuedAmount = transactions.Where(t => t.TransactionType == "ISSUE").Sum(t => t.Amount);
        var redeemedAmount = Math.Abs(transactions.Where(t => t.TransactionType == "REDEEM").Sum(t => t.Amount));
        var reversedAmount = transactions.Where(t => t.TransactionType == "REVERSAL").Sum(t => t.Amount);
        
        // Circulating balance is current sum of AvailableBalance for active cards
        var activeCards = await _dbContext.GiftCards
            .AsNoTracking()
            .Where(g => g.TenantId == tenantId && (g.Status == "ACTIVE" || g.Status == "DEPLETED"))
            .ToListAsync(ct);
            
        var circulatingBalance = activeCards.Sum(g => g.AvailableBalance);

        return Ok(new {
            kpis = new {
                issuedAmount,
                redeemedAmount,
                reversedAmount,
                circulatingBalance
            },
            ledger = transactions.OrderByDescending(t => t.CreatedAt).ToList()
        });
    }
}
