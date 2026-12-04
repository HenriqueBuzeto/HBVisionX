using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Turnover;

public class GetTurnoverDetailQuery : IRequest<TurnoverDetailDto>
{
    public Guid TenantId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? BranchId { get; set; }
    public int PeriodDays { get; set; } = 30;
    public string? AbcCriterion { get; set; } = TurnoverConstants.AbcByRevenue;
    public bool CanViewCosts { get; set; } = true;
}

public class GetTurnoverDetailQueryHandler : IRequestHandler<GetTurnoverDetailQuery, TurnoverDetailDto>
{
    private readonly AppDbContext _dbContext;
    private readonly ISender _sender;

    public GetTurnoverDetailQueryHandler(AppDbContext dbContext, ISender sender)
    {
        _dbContext = dbContext;
        _sender = sender;
    }

    public async Task<TurnoverDetailDto> Handle(GetTurnoverDetailQuery request, CancellationToken cancellationToken)
    {
        var product = await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Brand)
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.TenantId == request.TenantId && p.Id == request.ProductId, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.ProductId);

        // 1. Obtém o item calculado na consulta principal
        var allItems = await _sender.Send(new GetTurnoverItemsQuery
        {
            TenantId = request.TenantId,
            BranchId = request.BranchId,
            PeriodDays = request.PeriodDays,
            AbcCriterion = request.AbcCriterion,
            CanViewCosts = request.CanViewCosts
        }, cancellationToken);

        var item = allItems.FirstOrDefault(i => i.ProductId == request.ProductId);

        if (item == null)
        {
            // Fallback se não retornou na listagem
            item = new TurnoverItemDto(
                product.Id,
                product.Name,
                product.Sku,
                product.ProductType,
                product.BrandId,
                product.Brand?.Name,
                product.CategoryId,
                product.Category?.Name,
                request.BranchId ?? Guid.Empty,
                "Filial",
                0m, 0m, 0m, 0m, 0m,
                null, null, null, 0m,
                null, null, null,
                TurnoverConstants.CoverageNoDemand,
                TurnoverConstants.ClassNoSales,
                100m,
                request.AbcCriterion ?? TurnoverConstants.AbcByRevenue,
                "Sem movimentação encontrada"
            );
        }

        // 2. Saldos em todas as filiais da rede
        var allBranches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == request.TenantId && b.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var allBalances = await _dbContext.StockBalances
            .AsNoTracking()
            .Where(b => b.TenantId == request.TenantId && b.ProductId == request.ProductId)
            .ToListAsync(cancellationToken);

        var cutoff30Days = DateTimeOffset.UtcNow.AddDays(-30);
        var sales30Days = await _dbContext.SaleItems
            .AsNoTracking()
            .Include(si => si.Sale)
            .Where(si => si.TenantId == request.TenantId &&
                         si.ProductId == request.ProductId &&
                         si.Sale != null && si.Sale.Status == "completed" &&
                         si.Sale.SoldAt >= cutoff30Days)
            .GroupBy(si => si.BranchId)
            .Select(g => new { BranchId = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(g => g.BranchId, g => g.Qty, cancellationToken);

        var branchesBreakdown = allBranches.Select(b => {
            var bal = allBalances.FirstOrDefault(sb => sb.BranchId == b.Id);
            var phys = bal?.PhysicalQuantity ?? 0m;
            var avail = bal != null ? Math.Max(0m, bal.PhysicalQuantity - bal.ReservedQuantity - bal.BlockedQuantity - bal.QuarantineQuantity) : 0m;
            var sold30 = sales30Days.TryGetValue(b.Id, out var sQty) ? sQty : 0m;
            var uCost = request.CanViewCosts ? (bal?.AverageCost ?? product.Cost) : null;
            var tCost = (uCost.HasValue) ? uCost.Value * phys : (decimal?)null;

            return new BranchStockBreakdownDto(
                b.Id,
                b.Name,
                phys,
                avail,
                sold30,
                uCost,
                tCost
            );
        }).ToList();

        // 3. Evolução temporal recente (Últimos 30, 60 e 90 dias)
        var evolutionList = new List<TurnoverEvolutionDto>();
        var periods = new[] { (30, "Últimos 30 dias"), (60, "Últimos 60 dias"), (90, "Últimos 90 dias") };

        foreach (var (days, label) in periods)
        {
            var pStart = DateTimeOffset.UtcNow.AddDays(-days);
            var periodSales = await _dbContext.SaleItems
                .AsNoTracking()
                .Include(si => si.Sale)
                .Where(si => si.TenantId == request.TenantId &&
                             si.ProductId == request.ProductId &&
                             si.Sale != null && si.Sale.Status == "completed" &&
                             si.Sale.SoldAt >= pStart &&
                             (!request.BranchId.HasValue || si.BranchId == request.BranchId.Value))
                .ToListAsync(cancellationToken);

            var pQty = periodSales.Sum(s => s.Quantity);
            var pCogs = periodSales.Sum(s => s.TotalCostSnapshot ?? (s.UnitCostSnapshot.HasValue ? s.UnitCostSnapshot.Value * s.Quantity : (product.Cost ?? 0m) * s.Quantity));
            var pStockVal = item.CurrentStockValue ?? 0m;
            decimal? pTurnover = pStockVal > 0 ? Math.Round(pCogs / pStockVal, 2, MidpointRounding.ToEven) : null;

            evolutionList.Add(new TurnoverEvolutionDto(
                label,
                pQty,
                request.CanViewCosts ? pCogs : null,
                request.CanViewCosts ? pStockVal : 0m,
                pTurnover
            ));
        }

        var methodology = "Giro apurado pela fórmula oficial Oracle NetSuite / Dynamics 365: CMV do período dividido pelo Estoque Médio Valorizado histórico. " +
                          "Curva ABC parametrizada por contribuição decrescente com corte configurado. Cobertura calculada pelo estoque elegível dividido pela demanda média diária.";

        return new TurnoverDetailDto(
            item,
            branchesBreakdown,
            evolutionList,
            methodology
        );
    }
}
