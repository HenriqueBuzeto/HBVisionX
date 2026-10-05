using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Professions.DTOs;

namespace OticaSaas.Application.Modules.Professions.Queries;

public record ListProfessionsQuery(int Page = 1, int PageSize = 20, string? Search = null, bool? ActiveOnly = null) : IQuery<Result<PagedResult<ProfessionDto>>>;
