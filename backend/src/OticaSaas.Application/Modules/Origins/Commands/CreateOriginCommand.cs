using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Origins.DTOs;

namespace OticaSaas.Application.Modules.Origins.Commands;

public record CreateOriginCommand(CreateOriginDto Origin) : ICommand<Result<Guid>>;
