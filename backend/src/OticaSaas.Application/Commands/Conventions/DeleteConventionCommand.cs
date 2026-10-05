using OticaSaas.Application.Common;

namespace OticaSaas.Application.Commands.Conventions;

public record DeleteConventionCommand(Guid Id) : ICommand;
