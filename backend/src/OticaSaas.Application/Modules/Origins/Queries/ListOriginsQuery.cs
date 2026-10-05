using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Origins.DTOs;

namespace OticaSaas.Application.Modules.Origins.Queries;

public record ListOriginsQuery(int Page = 1, int PageSize = 20, string? Search = null, bool? ActiveOnly = null) : IQuery<Result<PagedResult<OriginDto>>>;
