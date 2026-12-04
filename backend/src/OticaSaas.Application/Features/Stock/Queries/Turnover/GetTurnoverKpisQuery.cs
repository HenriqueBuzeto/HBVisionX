using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;

namespace OticaSaas.Application.Features.Stock.Queries.Turnover;

public class GetTurnoverKpisQuery : IRequest<TurnoverKpisDto>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public int PeriodDays { get; set; } = 30;
    public string? AbcCriterion { get; set; } = TurnoverConstants.AbcByRevenue;
    public decimal ThresholdA { get; set; } = 80m;
    public decimal ThresholdB { get; set; } = 95m;
    public bool CanViewCosts { get; set; } = true;
}

public class GetTurnoverKpisQueryHandler : IRequestHandler<GetTurnoverKpisQuery, TurnoverKpisDto>
{
    private readonly ISender _sender;

    public GetTurnoverKpisQueryHandler(ISender sender)
    {
        _sender = sender;
    }

    public async Task<TurnoverKpisDto> Handle(GetTurnoverKpisQuery request, CancellationToken cancellationToken)
    {
        var items = await _sender.Send(new GetTurnoverItemsQuery
        {
            TenantId = request.TenantId,
            BranchId = request.BranchId,
            PeriodDays = request.PeriodDays,
            AbcCriterion = request.AbcCriterion,
            ThresholdA = request.ThresholdA,
            ThresholdB = request.ThresholdB,
            CanViewCosts = request.CanViewCosts,
            OnlyWithStock = false
        }, cancellationToken);

        var totalItems = items.Count;
        if (totalItems == 0)
        {
            return new TurnoverKpisDto(0m, 0m, request.CanViewCosts ? 0m : null, request.CanViewCosts ? 0m : null, 0, 0, 0, 0, 0, 0, 0);
        }

        // 1. CMV Consolidado e Estoque Médio Valorizado Consolidado
        decimal? totalValuedStock = request.CanViewCosts
            ? items.Sum(i => i.CurrentStockValue ?? 0m)
            : null;

        decimal? totalCogs = request.CanViewCosts
            ? items.Sum(i => i.TotalCogs ?? 0m)
            : null;

        decimal totalAvgInventory = items.Sum(i => i.AverageValuedInventory);
        decimal sumCogs = items.Sum(i => i.TotalCogs ?? 0m);

        // Giro Consolidado da Rede/Filial: CMV Consolidado / Estoque Médio Valorizado Consolidado (Oracle NetSuite / Dynamics 365 Standard)
        decimal avgTurnover = 0m;
        if (totalAvgInventory > 0)
        {
            avgTurnover = Math.Round(sumCogs / totalAvgInventory, 2, MidpointRounding.ToEven);
        }
        else if (sumCogs > 0)
        {
            avgTurnover = 99.99m;
        }

        // Itens com cobertura calculável (com consumo no período)
        var itemsWithCoverage = items.Where(i => i.CoverageDays.HasValue).ToList();
        var avgCoverage = itemsWithCoverage.Count > 0
            ? Math.Round(itemsWithCoverage.Average(i => i.CoverageDays!.Value), 1, MidpointRounding.ToEven)
            : 0m;

        var classA = items.Count(i => i.AbcClass == TurnoverConstants.ClassA);
        var classB = items.Count(i => i.AbcClass == TurnoverConstants.ClassB);
        var classC = items.Count(i => i.AbcClass == TurnoverConstants.ClassC);
        var noSales = items.Count(i => i.AbcClass == TurnoverConstants.ClassNoSales);

        var lowCoverage = items.Count(i => i.CoverageStatus == TurnoverConstants.CoverageLow || i.CoverageStatus == TurnoverConstants.CoverageStockout);
        var excessCoverage = items.Count(i => i.CoverageStatus == TurnoverConstants.CoverageExcess);

        return new TurnoverKpisDto(
            avgTurnover,
            avgCoverage,
            totalValuedStock,
            totalCogs,
            classA,
            classB,
            classC,
            noSales,
            totalItems,
            lowCoverage,
            excessCoverage
        );
    }
}
