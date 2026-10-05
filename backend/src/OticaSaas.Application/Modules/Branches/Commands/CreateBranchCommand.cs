using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Branches.DTOs;

namespace OticaSaas.Application.Modules.Branches.Commands;

public record CreateBranchCommand(CreateBranchRequest Request) : ICommand<Result<BranchDto>>;
