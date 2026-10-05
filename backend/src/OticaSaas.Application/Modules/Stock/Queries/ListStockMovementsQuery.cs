using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Stock.DTOs;

namespace OticaSaas.Application.Modules.Stock.Queries;

public record ListStockMovementsQuery(
    Guid? BranchId = null,
    Guid? ProductId = null,
    string? MovementType = null,
    DateTimeOffset? StartDate = null,
    DateTimeOffset? EndDate = null,
    int Page = 1,
    int PageSize = 20
) : IQuery<Result<PagedResult<StockMovementDto>>>;
