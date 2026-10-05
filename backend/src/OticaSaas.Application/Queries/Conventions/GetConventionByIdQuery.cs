using OticaSaas.Application.Common;
using OticaSaas.Application.DTOs;

namespace OticaSaas.Application.Queries.Conventions;

public record GetConventionByIdQuery(Guid Id) : IQuery<Result<ConventionDto>>;
