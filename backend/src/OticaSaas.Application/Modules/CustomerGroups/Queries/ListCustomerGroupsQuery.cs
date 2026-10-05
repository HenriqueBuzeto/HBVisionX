using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerGroups.DTOs;

namespace OticaSaas.Application.Modules.CustomerGroups.Queries;

public record ListCustomerGroupsQuery(int Page = 1, int PageSize = 20, string? Search = null, bool? ActiveOnly = null) : IQuery<Result<PagedResult<CustomerGroupDto>>>;
