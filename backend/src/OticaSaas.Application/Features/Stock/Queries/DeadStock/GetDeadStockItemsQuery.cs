using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Services;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.DeadStock;

public class GetDeadStockItemsQuery : IRequest<List<DeadStockItemDto>>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? BrandId { get; set; }
    public Guid? CategoryId { get; set; }
    public string? AgeRange { get; set; }
    public string? Situation { get; set; }
    public string? Search { get; set; }
    public bool OnlyWithStock { get; set; } = true;
    public bool CanViewCosts { get; set; } = true;
}

public class GetDeadStockItemsQueryHandler : IRequestHandler<GetDeadStockItemsQuery, List<DeadStockItemDto>>
{
    private readonly AppDbContext _dbContext;

    public GetDeadStockItemsQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<DeadStockItemDto>> Handle(GetDeadStockItemsQuery request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        // 1. Filiais do tenant
        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == request.TenantId && b.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var targetBranch = request.BranchId.HasValue
            ? branches.FirstOrDefault(b => b.Id == request.BranchId.Value)
            : branches.FirstOrDefault();

        if (targetBranch == null)
        {
            return new List<DeadStockItemDto>();
        }

        // 2. Consulta de produtos com controle de estoque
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

        var products = await productsQuery.OrderBy(p => p.Name).Take(200).ToListAsync(cancellationToken);
        if (products.Count == 0) return new List<DeadStockItemDto>();

        var productIds = products.Select(p => p.Id).ToList();

        // 3. Saldos físicos do estabelecimento selecionado
        var targetBalances = await _dbContext.StockBalances
            .AsNoTracking()
            .Include(b => b.Warehouse)
            .Where(b => b.TenantId == request.TenantId && b.BranchId == targetBranch.Id && productIds.Contains(b.ProductId))
            .ToListAsync(cancellationToken);

        // 4. Saldos de todas as outras filiais do tenant (para oportunidade de redistribuição)
        var otherBalances = await _dbContext.StockBalances
            .AsNoTracking()
            .Where(b => b.TenantId == request.TenantId && b.BranchId != targetBranch.Id && productIds.Contains(b.ProductId))
            .ToListAsync(cancellationToken);

        // 5. Políticas de reposição de todas as filiais
        var policies = await _dbContext.ReplenishmentPolicies
            .AsNoTracking()
            .Where(p => p.TenantId == request.TenantId && productIds.Contains(p.ProductId))
            .ToListAsync(cancellationToken);

        // 6. Última venda de cada produto por filial (SaleItem + Sale completed)
        var salesData = await _dbContext.SaleItems
            .AsNoTracking()
            .Include(si => si.Sale)
            .Where(si => si.TenantId == request.TenantId &&
                         si.Sale != null && si.Sale.Status == "completed" &&
                         si.ProductId.HasValue && productIds.Contains(si.ProductId.Value))
            .Select(si => new {
                si.ProductId,
                si.BranchId,
                SoldAt = si.Sale!.SoldAt,
                si.Quantity
            })
            .ToListAsync(cancellationToken);

        // 7. Primeira e última movimentação de entrada/ajuste (StockMovement)
        var movementsData = await _dbContext.StockMovements
            .AsNoTracking()
            .Where(sm => sm.TenantId == request.TenantId &&
                         sm.BranchId == targetBranch.Id &&
                         productIds.Contains(sm.ProductId) &&
                         sm.Status == "posted")
            .Select(sm => new {
                sm.ProductId,
                sm.CreatedAt,
                sm.MovementType
            })
            .ToListAsync(cancellationToken);

        // Dicionários em memória
        var targetBalancesByProduct = targetBalances.GroupBy(b => b.ProductId).ToDictionary(g => g.Key, g => g.First());
        var policiesByProductAndBranch = policies
            .GroupBy(p => (p.ProductId, p.BranchId))
            .ToDictionary(g => g.Key, g => g.First());

        var targetCnpjRoot = CnpjValidator.ExtractRoot(targetBranch.Cnpj);

        var result = new List<DeadStockItemDto>();

        foreach (var product in products)
        {
            targetBalancesByProduct.TryGetValue(product.Id, out var balance);

            var physical = balance?.PhysicalQuantity ?? 0m;
            var reserved = balance?.ReservedQuantity ?? 0m;
            var blocked = balance?.BlockedQuantity ?? 0m;
            var quarantine = balance?.QuarantineQuantity ?? 0m;
            var available = Math.Max(0m, physical - reserved - blocked - quarantine);

            if (request.OnlyWithStock && physical <= 0)
            {
                continue;
            }

            // Vendas na filial alvo
            var branchSales = salesData.Where(s => s.ProductId == product.Id && s.BranchId == targetBranch.Id).ToList();
            var lastSale = branchSales.OrderByDescending(s => s.SoldAt).FirstOrDefault();
            var lastSaleDate = lastSale?.SoldAt;
            var neverSold = (lastSaleDate == null);

            int? daysSinceLastSale = lastSaleDate.HasValue 
                ? (int)(now - lastSaleDate.Value).TotalDays 
                : null;

            // Movimentações físicas da filial
            var productMovements = movementsData.Where(m => m.ProductId == product.Id).OrderBy(m => m.CreatedAt).ToList();
            var firstMovement = productMovements.FirstOrDefault();
            var lastMovement = productMovements.LastOrDefault();

            var firstReceivedAt = firstMovement?.CreatedAt ?? product.CreatedAt;
            var lastMovementAt = lastMovement?.CreatedAt;

            int daysInInventory = (int)(now - firstReceivedAt).TotalDays;
            if (daysInInventory < 0) daysInInventory = 0;

            int? daysSinceLastMovement = lastMovementAt.HasValue 
                ? (int)(now - lastMovementAt.Value).TotalDays 
                : daysInInventory;

            // Política de reposição da filial atual
            policiesByProductAndBranch.TryGetValue((product.Id, targetBranch.Id), out var branchPolicy);
            var minStock = branchPolicy?.MinimumStock ?? 0m;
            var maxStock = branchPolicy?.MaximumStock ?? 0m;
            var excess = maxStock > 0 && available > maxStock ? available - maxStock : 0m;

            // Classificação da Situação de Giro
            string situation = DeadStockConstants.SituationActive;
            string situationLabel = "Rotatividade Regular";

            if (daysInInventory <= 30 && neverSold)
            {
                situation = DeadStockConstants.SituationRecentNoHistory;
                situationLabel = "Recente sem Histórico (< 30 dias)";
            }
            else if (neverSold)
            {
                situation = DeadStockConstants.SituationNeverSold;
                situationLabel = $"Nunca Vendido ({daysInInventory} dias em loja)";
            }
            else if (daysSinceLastSale >= 180)
            {
                situation = DeadStockConstants.SituationDeadStock;
                situationLabel = $"Estoque Encalhado (> 180 dias sem venda)";
            }
            else if (daysSinceLastSale >= 90)
            {
                situation = DeadStockConstants.SituationNoSales;
                situationLabel = $"Sem Venda (90–179 dias)";
            }
            else if (daysSinceLastSale >= 31)
            {
                situation = DeadStockConstants.SituationSlowMoving;
                situationLabel = $"Baixa Rotatividade (31–89 dias)";
            }
            else if (excess > 0)
            {
                situation = DeadStockConstants.SituationExcessCoverage;
                situationLabel = $"Excesso de Cobertura (+{excess} un)";
            }

            // Faixa de Antiguidade / Tempo sem Venda
            int referenceDays = daysSinceLastSale ?? daysInInventory;
            string ageRange = DeadStockConstants.AgeRangeUpTo30;

            if (referenceDays > 180) ageRange = DeadStockConstants.AgeRangeOver180;
            else if (referenceDays >= 91) ageRange = DeadStockConstants.AgeRange91To180;
            else if (referenceDays >= 61) ageRange = DeadStockConstants.AgeRange61To90;
            else if (referenceDays >= 31) ageRange = DeadStockConstants.AgeRange31To60;

            // Filtros de Situação e Faixa
            if (!string.IsNullOrWhiteSpace(request.Situation) && !situation.Equals(request.Situation, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(request.AgeRange) && !ageRange.Equals(request.AgeRange, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Custos e Valores (protegidos por permissão)
            decimal? unitCost = request.CanViewCosts ? (balance?.AverageCost ?? product.Cost) : null;
            decimal? totalCost = unitCost.HasValue ? unitCost.Value * physical : null;
            decimal? price = product.Price;
            decimal? totalPrice = price.HasValue ? price.Value * physical : null;

            // Análise de Oportunidades de Redistribuição para outras filiais
            var redistributionOpportunities = new List<RedistributionOpportunityDto>();

            // Se o produto estiver sem giro ou com sobra na filial de origem
            if ((available > 0 && (referenceDays >= 60 || excess > 0)))
            {
                var otherProductBalances = otherBalances.Where(ob => ob.ProductId == product.Id).ToList();

                foreach (var otherBal in otherProductBalances)
                {
                    var destBranch = branches.FirstOrDefault(b => b.Id == otherBal.BranchId);
                    if (destBranch == null) continue;

                    var destAvail = Math.Max(0m, otherBal.PhysicalQuantity - otherBal.ReservedQuantity - otherBal.BlockedQuantity - otherBal.QuarantineQuantity);
                    policiesByProductAndBranch.TryGetValue((product.Id, destBranch.Id), out var destPolicy);
                    var destMin = destPolicy?.MinimumStock ?? 0m;

                    // Vendas na filial de destino nos últimos 30 dias
                    var destSales30Days = salesData
                        .Where(s => s.ProductId == product.Id && s.BranchId == destBranch.Id && s.SoldAt >= now.AddDays(-30))
                        .Sum(s => s.Quantity);

                    // Oportunidade identificada: Destino tem demanda ou está abaixo do mínimo
                    if (destAvail < destMin || destSales30Days > 0)
                    {
                        var destDeficit = Math.Max(0m, destMin - destAvail);
                        var safeSourceSurplus = excess > 0 ? excess : Math.Max(0m, available - minStock);

                        if (safeSourceSurplus > 0)
                        {
                            var suggestedQty = Math.Min(safeSourceSurplus, Math.Max(1m, destDeficit > 0 ? destDeficit : destSales30Days));

                            var destCnpjRoot = CnpjValidator.ExtractRoot(destBranch.Cnpj);
                            var isSameCompany = !string.IsNullOrEmpty(targetCnpjRoot) &&
                                                !string.IsNullOrEmpty(destCnpjRoot) &&
                                                string.Equals(targetCnpjRoot, destCnpjRoot, StringComparison.OrdinalIgnoreCase);

                            var legalClass = isSameCompany
                                ? StockTransferConstants.ClassificationSameOwnerTransfer
                                : StockTransferConstants.ClassificationIntercompanySaleRequired;

                            var justification = isSameCompany
                                ? $"Origem com baixa rotação ({referenceDays}d sem venda). Destino com vendas recentes ({destSales30Days} un/mês) ou abaixo do mínimo ({destAvail}/{destMin} un)."
                                : $"Atenção: Estabelecimentos de empresas distintas. Remanejamento requer fluxo de Venda Intercompany com emissão fiscal correspondente.";

                            redistributionOpportunities.Add(new RedistributionOpportunityDto(
                                destBranch.Id,
                                destBranch.Name,
                                destBranch.Cnpj ?? "",
                                isSameCompany,
                                destAvail,
                                destMin,
                                destSales30Days,
                                suggestedQty,
                                justification,
                                legalClass
                            ));
                        }
                    }
                }
            }

            result.Add(new DeadStockItemDto(
                product.Id,
                product.Name,
                product.Sku,
                product.ProductType,
                product.BrandId,
                product.Brand?.Name,
                product.CategoryId,
                product.Category?.Name,
                targetBranch.Id,
                targetBranch.Name,
                balance?.WarehouseId,
                balance?.Warehouse?.Name,
                physical,
                reserved,
                blocked,
                quarantine,
                available,
                firstReceivedAt,
                lastMovementAt,
                lastMovementAt,
                lastSaleDate,
                daysSinceLastSale,
                daysSinceLastMovement,
                daysInInventory,
                neverSold,
                unitCost,
                totalCost,
                price,
                totalPrice,
                situation,
                situationLabel,
                ageRange,
                minStock,
                maxStock,
                excess,
                redistributionOpportunities
            ));
        }

        return result;
    }
}
