using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Stock.DTOs;

namespace OticaSaas.Application.Modules.Stock.Queries;

public record ListStockBalancesQuery(
    Guid? BranchId = null,
    Guid? ProductId = null,
    string? SearchQuery = null,
    int Page = 1,
    int PageSize = 20
) : IQuery<Result<PagedResult<StockBalanceDto>>>;
