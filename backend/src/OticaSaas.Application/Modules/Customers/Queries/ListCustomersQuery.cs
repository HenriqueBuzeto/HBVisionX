using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Customers.DTOs;

namespace OticaSaas.Application.Modules.Customers.Queries;

public record ListCustomersQuery(
    int Page = 1,
    int PageSize = 20,
    string? Search = null
) : IQuery<Result<PagedResult<CustomerDto>>>;
