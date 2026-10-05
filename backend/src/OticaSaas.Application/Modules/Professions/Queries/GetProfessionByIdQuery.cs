using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Professions.DTOs;

namespace OticaSaas.Application.Modules.Professions.Queries;

public record GetProfessionByIdQuery(Guid Id) : IQuery<Result<ProfessionDto>>;
