using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Branches.DTOs;
using OticaSaas.Application.Modules.Branches.Queries;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Branches.Handlers;

public class GetBranchQueryHandler : IQueryHandler<GetBranchQuery, Result<BranchDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly BranchRepository _repository;

    public GetBranchQueryHandler(ICurrentTenant currentTenant, BranchRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result<BranchDto>> Handle(GetBranchQuery query, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var branch = await _repository.GetByIdAsync(query.Id, tenantId, cancellationToken);

        if (branch == null)
            return Result<BranchDto>.Failure(new List<string> { "Filial não encontrada." });

        var dto = new BranchDto
        {
            Id = branch.Id,
            Name = branch.Name,
            Code = branch.Code,
            Cnpj = branch.Cnpj,
            Address = branch.Address,
            CreatedAt = branch.CreatedAt,
            UpdatedAt = branch.UpdatedAt
        };

        return Result<BranchDto>.Success(dto);
    }
}
