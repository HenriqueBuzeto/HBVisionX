using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Branches.DTOs;

namespace OticaSaas.Application.Modules.Branches.Queries;

public record GetBranchQuery(Guid Id) : IQuery<Result<BranchDto>>;
