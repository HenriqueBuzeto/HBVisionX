using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerTags.DTOs;

namespace OticaSaas.Application.Modules.CustomerTags.Queries;

public record ListCustomerTagsQuery(int Page = 1, int PageSize = 20, string? Search = null, bool? ActiveOnly = null) : IQuery<Result<PagedResult<CustomerTagDto>>>;
