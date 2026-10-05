using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.DTOs;

namespace OticaSaas.Application.Modules.Sales.Queries;

public record ListSalesQuery(
    Guid? BranchId = null,
    Guid? CustomerId = null,
    string? Status = null,
    DateTimeOffset? StartDate = null,
    DateTimeOffset? EndDate = null,
    int Page = 1,
    int PageSize = 20
) : IQuery<Result<PagedResult<SaleDto>>>;
