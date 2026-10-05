using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Branches.DTOs;

namespace OticaSaas.Application.Modules.Branches.Commands;

public record UpdateBranchCommand(Guid Id, UpdateBranchRequest Request) : ICommand<Result<BranchDto>>;
