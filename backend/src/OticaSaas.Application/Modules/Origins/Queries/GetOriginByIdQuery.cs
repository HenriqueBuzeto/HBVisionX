using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Origins.DTOs;

namespace OticaSaas.Application.Modules.Origins.Queries;

public record GetOriginByIdQuery(Guid Id) : IQuery<Result<OriginDto>>;
