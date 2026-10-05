using OticaSaas.Application.Common;
using OticaSaas.Application.DTOs;

namespace OticaSaas.Application.Queries.Conventions;

public record ListConventionsQuery(string? Search, bool? ActiveOnly, int Page, int PageSize) : IQuery<Result<PagedResult<ConventionDto>>>;
