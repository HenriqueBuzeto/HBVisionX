using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Turnover;

public class GetTurnoverItemsQuery : IRequest<List<TurnoverItemDto>>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? BrandId { get; set; }
    public Guid? CategoryId { get; set; }
    public string? AbcClass { get; set; }
    public string? AbcCriterion { get; set; } = TurnoverConstants.AbcByRevenue; // REVENUE, COGS, QUANTITY
    public int PeriodDays { get; set; } = 30;
    public decimal ThresholdA { get; set; } = 80m;
    public decimal ThresholdB { get; set; } = 95m;
    public string? Search { get; set; }
    public bool OnlyWithStock { get; set; } = false;
    public bool CanViewCosts { get; set; } = true;
}

public class GetTurnoverItemsQueryHandler : IRequestHandler<GetTurnoverItemsQuery, List<TurnoverItemDto>>
{
    private readonly AppDbContext _dbContext;

    public GetTurnoverItemsQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<TurnoverItemDto>> Handle(GetTurnoverItemsQuery request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var periodDays = request.PeriodDays > 0 ? request.PeriodDays : 30;
        var periodStart = now.AddDays(-periodDays);

        // 1. Obter filiais ativas do tenant
        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == request.TenantId && b.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var targetBranch = request.BranchId.HasValue
            ? branches.FirstOrDefault(b => b.Id == request.BranchId.Value)
            : branches.FirstOrDefault();

        if (targetBranch == null)
        {
            return new List<TurnoverItemDto>();
        }

        // 2. Consulta de produtos ativos com controle de estoque
        var productsQuery = _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Brand)
            .Include(p => p.Category)
            .Where(p => p.TenantId == request.TenantId && p.DeletedAt == null && p.StockControl);

        if (request.BrandId.HasValue)
            productsQuery = productsQuery.Where(p => p.BrandId == request.BrandId.Value);

        if (request.CategoryId.HasValue)
            productsQuery = productsQuery.Where(p => p.CategoryId == request.CategoryId.Value);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim().ToLower();
            productsQuery = productsQuery.Where(p => p.Name.ToLower().Contains(s) || (p.Sku != null && p.Sku.ToLower().Contains(s)));
        }

        var products = await productsQuery.OrderBy(p => p.Name).Take(300).ToListAsync(cancellationToken);
        if (products.Count == 0) return new List<TurnoverItemDto>();

        var productIds = products.Select(p => p.Id).ToList();

        // 3. Saldos físicos e elegíveis atuais da filial
        var currentBalances = await _dbContext.StockBalances
            .AsNoTracking()
            .Where(b => b.TenantId == request.TenantId && b.BranchId == targetBranch.Id && productIds.Contains(b.ProductId))
            .ToListAsync(cancellationToken);

        var balancesByProduct = currentBalances.GroupBy(b => b.ProductId).ToDictionary(g => g.Key, g => g.First());

        // 4. Vendas comerciais no período selecionado (SaleItem + Sale completed)
        var salesItems = await _dbContext.SaleItems
            .AsNoTracking()
            .Include(si => si.Sale)
            .Where(si => si.TenantId == request.TenantId &&
                         si.BranchId == targetBranch.Id &&
                         si.Sale != null && si.Sale.Status == "completed" &&
                         si.Sale.SoldAt >= periodStart &&
                         si.ProductId.HasValue && productIds.Contains(si.ProductId.Value))
            .Select(si => new {
                si.ProductId,
                si.Quantity,
                si.UnitPrice,
                si.LineTotal,
                UnitCost = si.UnitCostSnapshot,
                TotalCost = si.TotalCostSnapshot,
                SoldAt = si.Sale!.SoldAt
            })
            .ToListAsync(cancellationToken);

        // Agrupa vendas por produto
        var salesGrouped = salesItems
            .GroupBy(s => s.ProductId!.Value)
            .ToDictionary(g => g.Key, g => new {
                Quantity = g.Sum(x => x.Quantity),
                Revenue = g.Sum(x => x.LineTotal),
                // CMV oficial a partir do UnitCostSnapshot registrado na venda, ou custo de produto como fallback se snapshot não existir
                CogsFromSnapshot = g.Sum(x => x.TotalCost ?? (x.UnitCost.HasValue ? x.UnitCost.Value * x.Quantity : 0m))
            });

        // 5. Histórico de Ledger do período para cálculo do estoque médio histórico
        var movementsInPeriod = await _dbContext.StockMovements
            .AsNoTracking()
            .Where(m => m.TenantId == request.TenantId &&
                         m.BranchId == targetBranch.Id &&
                         productIds.Contains(m.ProductId) &&
                         m.CreatedAt >= periodStart &&
                         m.Status == "posted")
            .Select(m => new {
                m.ProductId,
                m.PhysicalDelta,
                m.PhysicalBefore,
                m.PhysicalAfter,
                m.AverageCostAfter,
                m.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var movementsGrouped = movementsInPeriod.GroupBy(m => m.ProductId).ToDictionary(g => g.Key, g => g.OrderBy(x => x.CreatedAt).ToList());

        // 6. Preparação inicial dos itens brutos
        var preliminaryItems = new List<TurnoverCalculationHelper>();

        foreach (var product in products)
        {
            balancesByProduct.TryGetValue(product.Id, out var balance);

            var physical = balance?.PhysicalQuantity ?? 0m;
            var reserved = balance?.ReservedQuantity ?? 0m;
            var blocked = balance?.BlockedQuantity ?? 0m;
            var quarantine = balance?.QuarantineQuantity ?? 0m;
            var available = Math.Max(0m, physical - reserved - blocked - quarantine);

            if (request.OnlyWithStock && physical <= 0)
            {
                continue;
            }

            salesGrouped.TryGetValue(product.Id, out var saleData);
            var qtySold = saleData?.Quantity ?? 0m;
            var grossRev = saleData?.Revenue ?? 0m;

            // Custo unitário oficial (custo médio ponderado do saldo ou custo do cadastro)
            var unitCost = balance?.AverageCost ?? product.Cost ?? 0m;
            var currentStockVal = unitCost * physical;

            // CMV Real: soma dos snapshots gravados no momento da venda. Se o snapshot não tiver sido gerado na época, usa unitCost * qtySold
            var cogs = (saleData?.CogsFromSnapshot > 0)
                ? saleData.CogsFromSnapshot
                : (qtySold * unitCost);

            // Estoque Médio Histórico no período:
            // Se houver movimentações no período, calcula a média ponderada ou amostral entre o início e o fim
            decimal avgValuedInventory;
            if (movementsGrouped.TryGetValue(product.Id, out var productMovements) && productMovements.Count > 0)
            {
                var initialQty = productMovements.First().PhysicalBefore;
                var finalQty = physical;
                var avgPhysical = (initialQty + finalQty) / 2m;
                if (avgPhysical < 0) avgPhysical = 0m;

                var avgCost = productMovements.Last().AverageCostAfter ?? unitCost;
                avgValuedInventory = Math.Round(avgPhysical * avgCost, 2, MidpointRounding.ToEven);
            }
            else
            {
                // Sem oscilações no período: o estoque médio foi o estoque constante
                avgValuedInventory = Math.Round(physical * unitCost, 2, MidpointRounding.ToEven);
            }

            // Giro = CMV / Estoque Médio Valorizado
            // Oracle NetSuite / Dynamics 365: Se estoque médio for zero ou dados insuficientes
            decimal? turnoverRatio = null;
            if (avgValuedInventory > 0)
            {
                turnoverRatio = Math.Round(cogs / avgValuedInventory, 4, MidpointRounding.ToEven);
            }
            else if (qtySold > 0 && avgValuedInventory == 0)
            {
                // Giro imediato (cross-docking ou venda rápida no mesmo dia do recebimento)
                turnoverRatio = 99.99m;
            }

            // Demanda Média Diária (base de dias do período)
            decimal avgDailyDemand = Math.Round(qtySold / (decimal)periodDays, 4, MidpointRounding.ToEven);

            // Cobertura em dias = Estoque Disponível Elegível / Demanda Média Diária
            decimal? coverageDays = null;
            string coverageStatus = TurnoverConstants.CoverageAdequate;

            if (available <= 0)
            {
                coverageStatus = TurnoverConstants.CoverageStockout;
                coverageDays = 0m;
            }
            else if (avgDailyDemand <= 0)
            {
                coverageStatus = TurnoverConstants.CoverageNoDemand;
                coverageDays = null; // Sem demanda no período, não colocar número arbitrário
            }
            else
            {
                coverageDays = Math.Round(available / avgDailyDemand, 1, MidpointRounding.ToEven);
                if (coverageDays < 15) coverageStatus = TurnoverConstants.CoverageLow;
                else if (coverageDays <= 60) coverageStatus = TurnoverConstants.CoverageAdequate;
                else if (coverageDays <= 90) coverageStatus = TurnoverConstants.CoverageAttention;
                else coverageStatus = TurnoverConstants.CoverageExcess;
            }

            preliminaryItems.Add(new TurnoverCalculationHelper
            {
                Product = product,
                Branch = targetBranch,
                PhysicalQuantity = physical,
                AvailableQuantity = available,
                ReservedQuantity = reserved,
                QuantitySold = qtySold,
                GrossRevenue = grossRev,
                TotalCogs = cogs,
                UnitCost = unitCost,
                CurrentStockValue = currentStockVal,
                AverageValuedInventory = avgValuedInventory,
                TurnoverRatio = turnoverRatio,
                AverageDailyDemand = avgDailyDemand,
                CoverageDays = coverageDays,
                CoverageStatus = coverageStatus
            });
        }

        // 7. Cálculo da Curva ABC Parametrizável (por Faturamento, CMV ou Quantidade)
        var criterion = string.IsNullOrWhiteSpace(request.AbcCriterion)
            ? TurnoverConstants.AbcByRevenue
            : request.AbcCriterion.ToUpperInvariant();

        // Determina o valor de contribuição de cada produto conforme o critério
        foreach (var item in preliminaryItems)
        {
            item.ContributionMetric = criterion switch
            {
                TurnoverConstants.AbcByCogs => item.TotalCogs,
                TurnoverConstants.AbcByQuantity => item.QuantitySold,
                _ => item.GrossRevenue
            };
        }

        var totalMetricSum = preliminaryItems.Sum(x => x.ContributionMetric);

        // Ordena por contribuição decrescente com desempate determinístico por nome do produto
        var sorted = preliminaryItems
            .OrderByDescending(x => x.ContributionMetric)
            .ThenBy(x => x.Product.Name)
            .ToList();

        decimal runningSum = 0m;
        var thresholdA = request.ThresholdA > 0 ? request.ThresholdA : 80m;
        var thresholdB = request.ThresholdB > thresholdA ? request.ThresholdB : 95m;

        foreach (var item in sorted)
        {
            if (item.ContributionMetric <= 0 || totalMetricSum <= 0)
            {
                item.AbcClass = TurnoverConstants.ClassNoSales;
                item.CumulativeShare = 100m;
                continue;
            }

            runningSum += item.ContributionMetric;
            var cumulativePct = Math.Round((runningSum / totalMetricSum) * 100m, 2, MidpointRounding.ToEven);
            item.CumulativeShare = cumulativePct;

            if (cumulativePct <= thresholdA || (runningSum - item.ContributionMetric == 0))
            {
                item.AbcClass = TurnoverConstants.ClassA;
            }
            else if (cumulativePct <= thresholdB)
            {
                item.AbcClass = TurnoverConstants.ClassB;
            }
            else
            {
                item.AbcClass = TurnoverConstants.ClassC;
            }
        }

        // 8. Filtros adicionais (por classe ABC)
        var filteredList = sorted;
        if (!string.IsNullOrWhiteSpace(request.AbcClass))
        {
            filteredList = filteredList
                .Where(x => string.Equals(x.AbcClass, request.AbcClass, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // 9. Mapeamento final para DTO, aplicando regras de segurança de custo
        return filteredList.Select(item => new TurnoverItemDto(
            item.Product.Id,
            item.Product.Name,
            item.Product.Sku,
            item.Product.ProductType,
            item.Product.BrandId,
            item.Product.Brand?.Name,
            item.Product.CategoryId,
            item.Product.Category?.Name,
            item.Branch.Id,
            item.Branch.Name,
            item.PhysicalQuantity,
            item.AvailableQuantity,
            item.ReservedQuantity,
            item.QuantitySold,
            item.GrossRevenue,
            request.CanViewCosts ? item.TotalCogs : null,
            request.CanViewCosts ? item.UnitCost : null,
            request.CanViewCosts ? item.CurrentStockValue : null,
            request.CanViewCosts ? item.AverageValuedInventory : 0m,
            item.TurnoverRatio,
            item.AverageDailyDemand,
            item.CoverageDays,
            item.CoverageStatus,
            item.AbcClass,
            item.CumulativeShare,
            criterion,
            item.AbcClass == TurnoverConstants.ClassNoSales ? "Sem movimentação de saída comercial no período" : null
        )).ToList();
    }

    private class TurnoverCalculationHelper
    {
        public Domain.Entities.Product Product { get; set; } = null!;
        public Domain.Entities.Branch Branch { get; set; } = null!;
        public decimal PhysicalQuantity { get; set; }
        public decimal AvailableQuantity { get; set; }
        public decimal ReservedQuantity { get; set; }
        public decimal QuantitySold { get; set; }
        public decimal GrossRevenue { get; set; }
        public decimal TotalCogs { get; set; }
        public decimal UnitCost { get; set; }
        public decimal CurrentStockValue { get; set; }
        public decimal AverageValuedInventory { get; set; }
        public decimal? TurnoverRatio { get; set; }
        public decimal AverageDailyDemand { get; set; }
        public decimal? CoverageDays { get; set; }
        public string CoverageStatus { get; set; } = TurnoverConstants.CoverageAdequate;
        public decimal ContributionMetric { get; set; }
        public decimal CumulativeShare { get; set; }
        public string AbcClass { get; set; } = TurnoverConstants.ClassNoSales;
    }
}
