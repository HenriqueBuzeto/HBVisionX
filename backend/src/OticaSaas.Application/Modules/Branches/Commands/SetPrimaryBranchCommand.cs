using OticaSaas.Application.Common;

namespace OticaSaas.Application.Modules.Branches.Commands;

public record SetPrimaryBranchCommand(Guid BranchId) : ICommand<Result>;
