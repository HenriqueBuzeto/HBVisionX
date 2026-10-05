using OticaSaas.Application.Common;

namespace OticaSaas.Application.Modules.Origins.Commands;

public record DeleteOriginCommand(Guid Id) : ICommand<Result>;
