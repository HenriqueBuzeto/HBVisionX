using OticaSaas.Application.Common;

namespace OticaSaas.Application.Modules.Branches.Commands;

public record DeleteBranchCommand(Guid Id) : ICommand<Result>;
