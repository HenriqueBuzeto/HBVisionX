using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;

namespace OticaSaas.Application.Features.Stock.Queries.DeadStock;

public class GetDeadStockKpisQuery : IRequest<DeadStockKpisDto>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public bool CanViewCosts { get; set; } = true;
}

public class GetDeadStockKpisQueryHandler : IRequestHandler<GetDeadStockKpisQuery, DeadStockKpisDto>
{
    private readonly ISender _sender;

    public GetDeadStockKpisQueryHandler(ISender sender)
    {
        _sender = sender;
    }

    public async Task<DeadStockKpisDto> Handle(GetDeadStockKpisQuery request, CancellationToken cancellationToken)
    {
        var items = await _sender.Send(new GetDeadStockItemsQuery
        {
            TenantId = request.TenantId,
            BranchId = request.BranchId,
            OnlyWithStock = true,
            CanViewCosts = request.CanViewCosts
        }, cancellationToken);

        var noSales90 = items.Count(i => i.DaysSinceLastSale >= 90 || (i.NeverSold && i.DaysInInventory >= 90));
        var neverSold = items.Count(i => i.NeverSold);
        var over180 = items.Count(i => i.DaysSinceLastSale >= 180 || (i.NeverSold && i.DaysInInventory >= 180));
        var excess = items.Count(i => i.ExcessQuantity > 0);
        var redistOpportunities = items.Sum(i => i.RedistributionOpportunities.Count);

        decimal? capitalTiedUp = request.CanViewCosts 
            ? items.Where(i => i.DaysSinceLastSale >= 90 || i.NeverSold).Sum(i => i.TotalCost ?? 0m) 
            : null;

        return new DeadStockKpisDto(
            noSales90,
            neverSold,
            over180,
            capitalTiedUp,
            excess,
            redistOpportunities
        );
    }
}
