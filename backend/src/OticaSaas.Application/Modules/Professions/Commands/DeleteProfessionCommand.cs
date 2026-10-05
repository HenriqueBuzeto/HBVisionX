using OticaSaas.Application.Common;

namespace OticaSaas.Application.Modules.Professions.Commands;

public record DeleteProfessionCommand(Guid Id) : ICommand<Result>;
