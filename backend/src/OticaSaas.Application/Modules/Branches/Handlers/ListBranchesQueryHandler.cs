using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Branches.DTOs;
using OticaSaas.Application.Modules.Branches.Queries;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Branches.Handlers;

public class ListBranchesQueryHandler : IQueryHandler<ListBranchesQuery, Result<List<BranchDto>>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly BranchRepository _repository;

    public ListBranchesQueryHandler(ICurrentTenant currentTenant, BranchRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result<List<BranchDto>>> Handle(ListBranchesQuery query, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var branches = await _repository.GetByTenantIdAsync(tenantId, cancellationToken);

        var dtos = branches.Select(b => new BranchDto
        {
            Id = b.Id,
            Name = b.Name,
            Code = b.Code,
            Cnpj = b.Cnpj,
            Address = b.Address,
            CreatedAt = b.CreatedAt,
            UpdatedAt = b.UpdatedAt
        }).ToList();

        return Result<List<BranchDto>>.Success(dtos);
    }
}
