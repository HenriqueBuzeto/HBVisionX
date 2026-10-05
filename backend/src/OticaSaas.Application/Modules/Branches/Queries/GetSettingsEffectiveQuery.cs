using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Branches.DTOs;

namespace OticaSaas.Application.Modules.Branches.Queries;

public record GetSettingsEffectiveQuery : IQuery<Result<SettingsEffectiveDto>>;
