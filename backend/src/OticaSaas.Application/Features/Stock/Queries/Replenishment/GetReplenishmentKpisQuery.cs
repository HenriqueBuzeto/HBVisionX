using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;

namespace OticaSaas.Application.Features.Stock.Queries.Replenishment;

public class GetReplenishmentKpisQuery : IRequest<ReplenishmentKpisDto>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
}

public class GetReplenishmentKpisQueryHandler : IRequestHandler<GetReplenishmentKpisQuery, ReplenishmentKpisDto>
{
    private readonly ISender _sender;

    public GetReplenishmentKpisQueryHandler(ISender sender)
    {
        _sender = sender;
    }

    public async Task<ReplenishmentKpisDto> Handle(GetReplenishmentKpisQuery request, CancellationToken cancellationToken)
    {
        var items = await _sender.Send(new GetReplenishmentItemsQuery
        {
            TenantId = request.TenantId,
            BranchId = request.BranchId
        }, cancellationToken);

        var belowMin = items.Count(i => i.StockStatus == ReplenishmentConstants.StockStatusBelowMinimum);
        var stockout = items.Count(i => i.StockStatus == ReplenishmentConstants.StockStatusStockout);
        var buySuggestions = items.Count(i => i.SuggestionType == ReplenishmentConstants.SuggestionTypeBuy);
        var transferSuggestions = items.Count(i => i.SuggestionType == ReplenishmentConstants.SuggestionTypeTransfer);
        var excess = items.Count(i => i.StockStatus == ReplenishmentConstants.StockStatusExcess);
        var noPolicy = items.Count(i => i.StockStatus == ReplenishmentConstants.StockStatusNoPolicy);

        // Capital estimado: soma das sugestões de compra
        var totalCapital = items
            .Where(i => i.SuggestionType == ReplenishmentConstants.SuggestionTypeBuy)
            .Sum(i => i.SuggestedQuantity * 50m); // Custo referencial médio se não especificado

        return new ReplenishmentKpisDto(
            belowMin,
            stockout,
            buySuggestions,
            transferSuggestions,
            excess,
            noPolicy,
            totalCapital
        );
    }
}
