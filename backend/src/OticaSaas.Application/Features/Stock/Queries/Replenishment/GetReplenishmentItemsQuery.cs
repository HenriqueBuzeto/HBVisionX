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

namespace OticaSaas.Application.Features.Stock.Queries.Replenishment;

public class GetReplenishmentItemsQuery : IRequest<List<ReplenishmentItemDto>>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? BrandId { get; set; }
    public Guid? CategoryId { get; set; }
    public string? StockStatus { get; set; }
    public string? Search { get; set; }
}

public class GetReplenishmentItemsQueryHandler : IRequestHandler<GetReplenishmentItemsQuery, List<ReplenishmentItemDto>>
{
    private readonly AppDbContext _dbContext;

    public GetReplenishmentItemsQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<ReplenishmentItemDto>> Handle(GetReplenishmentItemsQuery request, CancellationToken cancellationToken)
    {
        // 1. Carrega filiais do tenant
        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == request.TenantId && b.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var targetBranch = request.BranchId.HasValue 
            ? branches.FirstOrDefault(b => b.Id == request.BranchId.Value) 
            : branches.FirstOrDefault();

        if (targetBranch == null)
        {
            return new List<ReplenishmentItemDto>();
        }

        // 2. Query de produtos elegíveis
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
        if (products.Count == 0) return new List<ReplenishmentItemDto>();

        var productIds = products.Select(p => p.Id).ToList();

        // 3. Carrega saldos atuais do estabelecimento alvo
        var stockBalances = await _dbContext.StockBalances
            .AsNoTracking()
            .Where(sb => sb.TenantId == request.TenantId && sb.BranchId == targetBranch.Id && productIds.Contains(sb.ProductId))
            .ToListAsync(cancellationToken);

        // 4. Carrega saldos de todas as outras filiais do tenant (para inteligência multifilial)
        var otherBalances = await _dbContext.StockBalances
            .AsNoTracking()
            .Where(sb => sb.TenantId == request.TenantId && sb.BranchId != targetBranch.Id && productIds.Contains(sb.ProductId))
            .ToListAsync(cancellationToken);

        // 5. Carrega políticas de reposição configuradas para o estabelecimento alvo
        var policies = await _dbContext.ReplenishmentPolicies
            .AsNoTracking()
            .Include(p => p.PreferredSupplier)
            .Where(p => p.TenantId == request.TenantId && p.BranchId == targetBranch.Id && productIds.Contains(p.ProductId))
            .ToListAsync(cancellationToken);

        // 6. Carrega transferências em trânsito com destino ao estabelecimento alvo
        var inTransitItems = await _dbContext.StockTransferItems
            .AsNoTracking()
            .Include(ti => ti.StockTransfer)
            .Where(ti => ti.StockTransfer.TenantId == request.TenantId &&
                         ti.StockTransfer.DestinationBranchId == targetBranch.Id &&
                         (ti.StockTransfer.Status == StockTransferConstants.StatusDispatched || 
                          ti.StockTransfer.Status == StockTransferConstants.StatusInTransit ||
                          ti.StockTransfer.Status == StockTransferConstants.StatusReadyToDispatch) &&
                         productIds.Contains(ti.ProductId))
            .ToListAsync(cancellationToken);

        // 7. Carrega pedidos de compra pendentes de recebimento (aprovados / enviados ao fornecedor)
        var pendingPoItems = await _dbContext.PurchaseOrderItems
            .AsNoTracking()
            .Include(poi => poi.PurchaseOrder)
            .Where(poi => poi.PurchaseOrder!.TenantId == request.TenantId &&
                          poi.PurchaseOrder.BranchId == targetBranch.Id &&
                          (poi.PurchaseOrder.Status == PurchaseOrderStatus.Approved ||
                           poi.PurchaseOrder.Status == PurchaseOrderStatus.SentToSupplier ||
                           poi.PurchaseOrder.Status == PurchaseOrderStatus.SupplierConfirmed ||
                           poi.PurchaseOrder.Status == PurchaseOrderStatus.PartiallyReceived) &&
                          poi.ProductId.HasValue && productIds.Contains(poi.ProductId.Value))
            .ToListAsync(cancellationToken);

        // 8. Demanda média comercial real: Vendas concluídas nos últimos 30 dias (excluindo ajustes/transferências)
        var cutoffDate = DateTimeOffset.UtcNow.AddDays(-30);
        var salesItems = await _dbContext.SaleItems
            .AsNoTracking()
            .Include(si => si.Sale)
            .Where(si => si.TenantId == request.TenantId &&
                         si.BranchId == targetBranch.Id &&
                         si.Sale != null && si.Sale.Status == "completed" &&
                         si.Sale.SoldAt >= cutoffDate &&
                         si.ProductId.HasValue && productIds.Contains(si.ProductId.Value))
            .ToListAsync(cancellationToken);

        // Agrupamentos em memória para alta performance
        var balancesByProduct = stockBalances.GroupBy(b => b.ProductId).ToDictionary(g => g.Key, g => g.First());
        var policiesByProduct = policies.GroupBy(p => p.ProductId).ToDictionary(g => g.Key, g => g.First());
        
        var inTransitByProduct = inTransitItems
            .GroupBy(i => i.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => Math.Max(0, x.DispatchedQuantity > 0 ? x.DispatchedQuantity - x.ReceivedQuantity : x.ApprovedQuantity)));

        var pendingPoByProduct = pendingPoItems
            .GroupBy(i => i.ProductId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.QuantityPending));

        var salesByProduct = salesItems
            .GroupBy(i => i.ProductId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var targetCnpjRoot = CnpjValidator.ExtractRoot(targetBranch.Cnpj);

        var result = new List<ReplenishmentItemDto>();

        foreach (var product in products)
        {
            balancesByProduct.TryGetValue(product.Id, out var balance);
            policiesByProduct.TryGetValue(product.Id, out var policy);

            inTransitByProduct.TryGetValue(product.Id, out var inTransitQty);
            pendingPoByProduct.TryGetValue(product.Id, out var pendingPoQty);
            salesByProduct.TryGetValue(product.Id, out var totalSalesQty);

            // Saldos físicos e elegíveis
            var physical = balance?.PhysicalQuantity ?? 0m;
            var reserved = balance?.ReservedQuantity ?? 0m;
            var blocked = balance?.BlockedQuantity ?? 0m;
            var quarantine = balance?.QuarantineQuantity ?? 0m;

            // Estoque Elegível próprio
            var eligible = Math.Max(0m, physical - reserved - blocked - quarantine);
            
            // Posição Projetada = Elegivel + EntradasConfirmadasPendentes - DemandasComprometidas
            // Demandas comprometidas já foram deduzidas nas reservas do saldo elegível
            var projected = eligible + inTransitQty + pendingPoQty;

            // Demanda Média Diária (base 30 dias)
            var reviewDays = policy?.ReviewPeriodDays > 0 ? policy.ReviewPeriodDays : 30;
            var avgDailyDemand = Math.Round(totalSalesQty / (decimal)reviewDays, 4, MidpointRounding.ToEven);

            // Parâmetros de Reposição
            var method = policy?.Method ?? ReplenishmentConstants.MethodMinMax;
            var minStock = policy?.MinimumStock ?? 0m;
            var maxStock = policy?.MaximumStock ?? 0m;
            var safetyStock = policy?.SafetyStock ?? 0m;
            var leadTime = policy?.LeadTimeDays ?? 7;
            var minLot = policy?.MinLotSize > 0 ? policy.MinLotSize : 1m;
            var multLot = policy?.MultipleLotSize > 0 ? policy.MultipleLotSize : 1m;

            // Ponto de Pedido: DemandaMediaDiaria * LeadTime + SafetyStock (se ReorderPoint for 0 ou método exigir)
            var reorderPoint = policy?.ReorderPoint > 0 
                ? policy.ReorderPoint 
                : Math.Round((avgDailyDemand * leadTime) + safetyStock, 2, MidpointRounding.ToEven);

            decimal suggestedQty = 0m;
            string stockStatus = ReplenishmentConstants.StockStatusNormal;
            string calcReason = string.Empty;
            string suggestionType = ReplenishmentConstants.SuggestionTypeNone;

            // Classificação de Status
            if (policy == null)
            {
                stockStatus = ReplenishmentConstants.StockStatusNoPolicy;
                calcReason = "Produto sem política de reposição configurada. Usando limites padrão.";
            }
            else if (eligible == 0 && projected == 0)
            {
                stockStatus = ReplenishmentConstants.StockStatusStockout;
            }
            else if (projected < minStock || (method == ReplenishmentConstants.MethodReorderPoint && projected <= reorderPoint))
            {
                stockStatus = ReplenishmentConstants.StockStatusBelowMinimum;
            }
            else if (maxStock > 0 && projected > maxStock)
            {
                stockStatus = ReplenishmentConstants.StockStatusExcess;
                calcReason = $"Estoque projetado ({projected}) acima do estoque máximo configurado ({maxStock}).";
            }

            // Cálculo da Quantidade Sugerida
            if (policy != null && policy.IsActive)
            {
                if (method == ReplenishmentConstants.MethodMinMax)
                {
                    if (projected <= minStock)
                    {
                        var rawDeficit = Math.Max(0m, maxStock - projected);
                        suggestedQty = ApplyLotMultiples(rawDeficit, minLot, multLot);
                        if (maxStock > 0 && (projected + suggestedQty) > maxStock)
                        {
                            calcReason = $"MIN_MAX: Posição projetada ({projected}) atingiu o mínimo ({minStock}). Meta máxima: {maxStock}. Lote múltiplo ({multLot}) ajustou sugestão para {suggestedQty} un respeitando embalagem.";
                        }
                        else
                        {
                            calcReason = $"MIN_MAX: Posição projetada ({projected}) atingiu o mínimo ({minStock}). Meta máxima: {maxStock}.";
                        }
                    }
                    else
                    {
                        calcReason = $"MIN_MAX: Posição projetada ({projected}) está acima do mínimo ({minStock}). Sem reposição necessária.";
                    }
                }
                else if (method == ReplenishmentConstants.MethodReorderPoint)
                {
                    if (projected <= reorderPoint)
                    {
                        var targetMax = maxStock > 0 ? maxStock : (reorderPoint + safetyStock);
                        var rawDeficit = Math.Max(0m, targetMax - projected);
                        suggestedQty = ApplyLotMultiples(rawDeficit, minLot, multLot);
                        calcReason = $"REORDER_POINT: Posição ({projected}) <= Ponto de Pedido ({reorderPoint}) [Demanda: {avgDailyDemand}/dia, LeadTime: {leadTime}d, Segurança: {safetyStock}].";
                    }
                    else
                    {
                        calcReason = $"REORDER_POINT: Posição projetada ({projected}) está acima do Ponto de Pedido ({reorderPoint}).";
                    }
                }
                else if (method == ReplenishmentConstants.MethodOnDemand)
                {
                    if (projected < safetyStock)
                    {
                        var rawDeficit = Math.Max(0m, safetyStock - projected);
                        suggestedQty = ApplyLotMultiples(rawDeficit, minLot, multLot);
                        calcReason = $"ON_DEMAND: Posição projetada ({projected}) atingiu limite de segurança ({safetyStock}).";
                    }
                    else
                    {
                        calcReason = $"ON_DEMAND: Sob encomenda/demanda documentada. Sem ordens de reposição contínua.";
                    }
                }
                else // MANUAL
                {
                    if (minStock > 0 && projected <= minStock)
                    {
                        var rawDeficit = Math.Max(0m, maxStock - projected);
                        suggestedQty = ApplyLotMultiples(rawDeficit, minLot, multLot);
                        calcReason = $"MANUAL: Posição ({projected}) <= Mínimo manual ({minStock}).";
                    }
                    else
                    {
                        calcReason = "MANUAL: Níveis definidos manualmente sem necessidade imediata.";
                    }
                }
            }

            // Análise Multifilial (Disponibilidade em outras filiais)
            var otherBranchesAvailability = new List<BranchAvailabilityDto>();
            bool hasSurplusInSameCompany = false;

            var productOtherBalances = otherBalances.Where(ob => ob.ProductId == product.Id).ToList();
            foreach (var ob in productOtherBalances)
            {
                var branchInfo = branches.FirstOrDefault(b => b.Id == ob.BranchId);
                if (branchInfo == null) continue;

                var avail = Math.Max(0m, ob.PhysicalQuantity - ob.ReservedQuantity - ob.BlockedQuantity - ob.QuarantineQuantity);
                if (avail <= 0) continue;

                var obCnpjRoot = CnpjValidator.ExtractRoot(branchInfo.Cnpj);
                var isSameCompany = !string.IsNullOrEmpty(targetCnpjRoot) && 
                                    !string.IsNullOrEmpty(obCnpjRoot) && 
                                    string.Equals(targetCnpjRoot, obCnpjRoot, StringComparison.OrdinalIgnoreCase);

                // Excesso se tiver saldo razoável (por exemplo > 2 unidades)
                var excess = avail > 2 ? avail - 2 : 0m;
                if (excess > 0 && isSameCompany)
                {
                    hasSurplusInSameCompany = true;
                }

                otherBranchesAvailability.Add(new BranchAvailabilityDto(
                    branchInfo.Id,
                    branchInfo.Name,
                    branchInfo.Cnpj ?? "",
                    isSameCompany,
                    avail,
                    excess
                ));
            }

            // Se sugerido > 0: decidir se compra ou sugere transferência entre filiais da mesma PJ
            if (suggestedQty > 0)
            {
                if (hasSurplusInSameCompany)
                {
                    suggestionType = ReplenishmentConstants.SuggestionTypeTransfer;
                    calcReason += " Disponibilidade identificada em outra filial da mesma empresa (sugestão de abastecimento interno).";
                }
                else
                {
                    suggestionType = ReplenishmentConstants.SuggestionTypeBuy;
                    calcReason += " Nenhuma filial da mesma empresa possui sobra elegível. Sugestão de compra mercantil.";
                }
            }

            result.Add(new ReplenishmentItemDto(
                product.Id,
                product.Name,
                product.Sku,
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
                eligible,
                inTransitQty,
                pendingPoQty,
                0m, // Demandas comprometidas já foram debitadas do elegível
                projected,
                policy?.Id,
                method,
                minStock,
                maxStock,
                safetyStock,
                reorderPoint,
                leadTime,
                minLot,
                multLot,
                avgDailyDemand,
                suggestedQty,
                suggestionType,
                stockStatus,
                calcReason,
                policy?.PreferredSupplierId,
                policy?.PreferredSupplier?.Name,
                otherBranchesAvailability,
                policy?.Version ?? 1
            ));
        }

        if (!string.IsNullOrWhiteSpace(request.StockStatus))
        {
            result = result.Where(r => r.StockStatus.Equals(request.StockStatus, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return result;
    }

    private static decimal ApplyLotMultiples(decimal deficit, decimal minLot, decimal multipleLot)
    {
        if (deficit <= 0) return 0m;
        var qty = Math.Max(deficit, minLot);
        if (multipleLot > 1)
        {
            var remainder = qty % multipleLot;
            if (remainder > 0)
            {
                qty += (multipleLot - remainder);
            }
        }
        return Math.Round(qty, 2, MidpointRounding.ToEven);
    }
}
